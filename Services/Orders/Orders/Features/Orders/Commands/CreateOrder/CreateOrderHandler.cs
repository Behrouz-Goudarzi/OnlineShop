using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Orders.Domain.Orders;
using System.Security.Claims;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.ValueObjects;
using Microsoft.Extensions.Options;
using OnlineShop.Shared.Seedwork.Errors;
using OnlineShop.Shared.Seedwork.Idempotency;
using OnlineShop.Shared.Seedwork.Pricing;
namespace OnlineShop.Services.Orders.Features.Orders.Commands.CreateOrder;
internal static class CreateOrderHandler
{
    internal static async Task<IResult> HandleAsync(CreateOrderRequest request, HttpRequest httpRequest, OrdersDbContext db, ClaimsPrincipal principal, IProductSnapshotReader products, IPaymentChannelSnapshotReader paymentChannels, ICashOnDeliveryPolicy cashOnDelivery, IShippingQuoteReader shippingQuotes, IShippingSlotReserver slotCapacity, IInventoryReservationService reservations, ICouponService coupons, IOptions<PricingOptions> pricingOptions, Currency currency, CancellationToken cancellationToken)
    {
        var idempotencyKey = httpRequest.Headers["Idempotency-Key"].FirstOrDefault()?.Trim();
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 128)
            return Results.Problem("هدر Idempotency-Key الزامی و حداکثر ۱۲۸ کاراکتر است.", statusCode: StatusCodes.Status400BadRequest);
        var customerId = Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var parsedCustomerId)
            ? parsedCustomerId
            : (Guid?)null;
        // D-21: one key means one intent. The fingerprint is built from what the request means — who
        // places it, what is bought, which coupon and which delivery choice — so reordering JSON
        // properties is not a different request, while changing a line, a quantity or the coupon is.
        var fingerprint = RequestFingerprint.Compute(
            customerId,
            request.CouponCode,
            request.PaymentChannelId,
            request.ShippingMethodId,
            request.ShippingZoneId,
            request.DeliverySlotId,
            request.DeliveryDate?.ToString("O"),
            request.Confirm,
            request.Lines.OrderBy(line => line.ProductId).Select(line => $"{line.ProductId}:{line.Quantity}"));
        if (await ReplayAsync() is { } replayed) return replayed;
        var customerName = principal.FindFirstValue(ClaimTypes.Email) ?? request.CustomerName;
        var order = Order.Create(customerId, customerName, currency);
        order.SetIdempotencyKey(idempotencyKey);
        order.SetRequestFingerprint(fingerprint);
        var snapshots = await products.GetManyAsync(request.Lines.Select(line => line.ProductId).Distinct().ToArray(), cancellationToken);
        var productsById = snapshots.ToDictionary(product => product.ProductId);
        var pricedInputs = new List<PricingLineInput>(request.Lines.Count);
        foreach (var line in request.Lines)
        {
            if (!productsById.TryGetValue(line.ProductId, out var product))
                return Results.Problem("یکی از کالاها پیدا نشد یا برای فروش در دسترس نیست.", statusCode: StatusCodes.Status400BadRequest);
            pricedInputs.Add(new PricingLineInput(product.ProductId, product.Name, product.UnitPrice, line.Quantity,
                product.ByWeight, product.MinimumQuantity, product.Increment, product.MaximumQuantity, product.DiscountTiers));
        }

        // D-02: the order is priced by the same calculator the checkout quote uses, so the amount
        // the customer confirmed is the amount stored on the order, and quantity rules are checked
        // in one place. A violation surfaces as a 400 with the stable cart.quantity_invalid code.
        var quote = PricingCalculator.Quote(pricedInputs, pricingOptions.Value, currency.Code);
        foreach (var priced in quote.Lines)
        {
            var product = productsById[priced.ProductId];
            order.AddLine(CatalogProductId.From(priced.ProductId), priced.Name, priced.UnitPrice, priced.Quantity,
                PricingCalculator.TierPercent(priced.Quantity, product.DiscountTiers), product.NonReturnable,
                priced.TaxRate, priced.Tax);
        }

        // D-03/D-10: the coupon is re-validated here, at the moment the order is written, because
        // it may have expired or hit its limit since the customer applied it in the cart.
        CouponValidation? appliedCoupon = null;
        if (!string.IsNullOrWhiteSpace(request.CouponCode))
        {
            var payable = quote.Subtotal - quote.Discount;
            appliedCoupon = await coupons.ValidateAsync(request.CouponCode, payable, customerId, cancellationToken);
            if (!appliedCoupon.IsValid)
                return Results.Problem(
                    title: "کد تخفیف اعمال نشد",
                    detail: appliedCoupon.Reason,
                    statusCode: StatusCodes.Status422UnprocessableEntity,
                    extensions: new Dictionary<string, object?> { ["code"] = appliedCoupon.ErrorCode });
            order.ApplyCoupon(appliedCoupon.CouponId!.Value, appliedCoupon.Code!, appliedCoupon.Discount);
        }
        // The channel lives in Payments, so its existence is cross-context data, not an Order invariant.
        // Checking it here keeps an unpayable order from ever being written.
        if (request.PaymentChannelId.HasValue)
        {
            var channel = await paymentChannels.GetAsync(request.PaymentChannelId.Value, cancellationToken);
            if (channel is null || !channel.IsActive)
                return Results.Problem("کانال پرداخت انتخاب‌شده وجود ندارد یا غیرفعال است.", statusCode: StatusCodes.Status400BadRequest);
            // D-09: cash on delivery is only offered under the configured amount ceiling and in the
            // enabled cities. Payments owns the rule; Orders asks before it writes the order.
            if (channel.IsCashOnDelivery)
            {
                var cod = cashOnDelivery.Evaluate(order.Total, request.City);
                if (!cod.Allowed)
                    return Results.Problem(title: "پرداخت در محل برای این سفارش مجاز نیست", detail: cod.Reason,
                        statusCode: StatusCodes.Status422UnprocessableEntity,
                        extensions: new Dictionary<string, object?> { ["code"] = cod.Code });
            }
            order.SetPaymentChannel(PaymentChannelId.From(request.PaymentChannelId.Value));
        }
        if (request.ShippingMethodId.HasValue != request.ShippingZoneId.HasValue
            || (request.DeliverySlotId.HasValue && !request.ShippingMethodId.HasValue))
            return Results.Problem("روش ارسال و منطقهٔ تحویل باید با هم انتخاب شوند.", statusCode: StatusCodes.Status400BadRequest);
        var isBackOffice = principal.IsInRole("BackOffice") || principal.IsInRole("Admin");
        if (request.Confirm && !isBackOffice && (!request.ShippingMethodId.HasValue || !request.ShippingZoneId.HasValue))
            return Results.Problem("برای تأیید سفارش، روش ارسال و منطقهٔ تحویل لازم است.", statusCode: StatusCodes.Status400BadRequest);
        if (request.ShippingMethodId is { } methodId && request.ShippingZoneId is { } zoneId)
        {
            var shippingFee = await shippingQuotes.GetFeeAsync(order.Total, zoneId, methodId, request.DeliverySlotId, cancellationToken);
            if (!shippingFee.HasValue)
                return Results.Problem("روش ارسال یا منطقهٔ انتخاب‌شده فعال یا معتبر نیست.", statusCode: StatusCodes.Status400BadRequest);
            order.SetShipping(methodId, zoneId, request.DeliverySlotId, shippingFee.Value, request.DeliveryDate);
        }

        if (request.Confirm) order.Confirm();

        // D-15/D-21: the key is claimed before any work that can be wasted. The order row itself
        // carries the unique key, so the first request to insert it wins and every duplicate blocks
        // on the index until the winner commits, then replays the winner's order instead of holding a
        // second unit or a second delivery place. The claim stays uncommitted until all the holds
        // below have succeeded, so a refused order leaves no row behind and never consumes the key.
        await using var claim = await db.Database.BeginTransactionAsync(cancellationToken);
        Guid? heldSlotId = null;
        DateOnly? heldSlotDate = null;
        try
        {
            db.Set<Order>().Add(order);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // The unique index on IdempotencyKey is the final arbiter when identical keys race.
                // The row this insert lost to is committed by now, so the replay finds it.
                await RollbackClaimAsync();
                return await ReplayAsync(attempts: 3) ?? throw new DbUpdateException(
                    "The order could not be saved and no order with this Idempotency-Key exists.");
            }

            // §8: the delivery place is taken with a conditional update, so two checkouts can never
            // take the last place in the same slot. A full slot is a 409 that carries the alternatives,
            // which is exactly what the storefront needs to re-offer them.
            if (request.DeliverySlotId is { } slotId && request.DeliveryDate is { } deliveryDate)
            {
                if (!await slotCapacity.ReserveAsync(slotId, deliveryDate, cancellationToken))
                {
                    await RollbackClaimAsync();
                    return Results.Problem(title: "بازهٔ تحویل انتخابی تکمیل شد",
                        detail: "ظرفیت این بازهٔ تحویل در این روز پر شده است؛ بازهٔ دیگری را انتخاب کنید.",
                        statusCode: StatusCodes.Status409Conflict,
                        extensions: new Dictionary<string, object?> { ["code"] = ErrorCodes.ShippingSlotFull });
                }
                heldSlotId = slotId;
                heldSlotDate = deliveryDate;
            }

            // Stock is held before the order is committed. A failure here means the shop cannot ship
            // it, so the customer gets a clear 409 instead of an order that can never be fulfilled,
            // and the claim is rolled back so the key stays free for a corrected retry.
            if (order.Status == OrderStatus.PendingPayment)
            {
                var reservation = await reservations.ReserveAsync(new InventoryReservationRequest(
                    order.Id.Value,
                    idempotencyKey,
                    order.Lines.Select(line => new InventoryReservationLine(line.ProductId.Value, line.Quantity)).ToArray(),
                    order.PaymentExpiresAt ?? DateTimeOffset.UtcNow.AddMinutes(20)), cancellationToken);
                if (!reservation.Succeeded)
                {
                    await RollbackClaimAsync();
                    // The place is only ever held for an order that is committed, so a refusal gives it back.
                    await ReleaseHeldSlotAsync();
                    return Results.Problem(reservation.FailureReason ?? "موجودی کافی برای تکمیل سفارش وجود ندارد.",
                        statusCode: StatusCodes.Status409Conflict);
                }
            }

            // The redemption row is written only after the order is claimed, so a refused order leaves
            // no orphan. Usage is not counted until payment succeeds (D-10).
            if (appliedCoupon is { IsValid: true })
                await coupons.ReserveAsync(appliedCoupon.CouponId!.Value, order.Id.Value, customerId,
                    appliedCoupon.Discount, cancellationToken);

            await claim.CommitAsync(cancellationToken);
            return Results.Created($"/api/orders/{order.Id.Value}", new CreateOrderResponse(order.Id.Value, OrderNumberFormatter.Format(order.OrderNumber), order.Status.ToString(), order.Total, order.ShippingFee, order.Currency.Code));
        }
        catch
        {
            // An order that was never committed must not keep a delivery place or a stock hold.
            await RollbackClaimAsync();
            await reservations.ReleaseAsync(order.Id.Value, "order-write-failed", CancellationToken.None);
            await ReleaseHeldSlotAsync();
            throw;
        }

        async Task RollbackClaimAsync()
        {
            // The rollback must run even when the caller has gone away, hence no request token here.
            await claim.RollbackAsync(CancellationToken.None);
        }

        async Task ReleaseHeldSlotAsync()
        {
            if (heldSlotId is not { } id || heldSlotDate is not { } date) return;
            heldSlotId = null;
            heldSlotDate = null;
            // The release must run even when the caller has gone away, hence no request token here.
            await slotCapacity.ReleaseAsync(id, date, CancellationToken.None);
        }

        // D-21/D-15: one key means one order. A repeated request gets the order that already carries
        // the key; reusing the key for a different request is refused, because handing back the first
        // order would give the client something it never asked for. The summary projection keeps the
        // money arithmetic in SQL, since Order.Total is computed from lines the projection never loads.
        async Task<IResult?> ReplayAsync(int attempts = 1)
        {
            for (var attempt = 0; attempt < attempts; attempt++)
            {
                if (attempt > 0) await Task.Delay(25, cancellationToken);
                var prior = await db.Query<Order>().Where(x => x.IdempotencyKey == idempotencyKey)
                    .SelectSummary().FirstOrDefaultAsync(cancellationToken);
                if (prior is null) continue;
                if (prior.CustomerId != customerId && !principal.IsInRole("BackOffice") && !principal.IsInRole("Admin"))
                    return Results.Forbid();
                if (prior.RequestFingerprint is { Length: > 0 } stored
                    && !string.Equals(stored, fingerprint, StringComparison.Ordinal))
                    return Results.Problem(
                        title: "کلید Idempotency-Key برای درخواست متفاوتی تکرار شده است",
                        detail: "همین Idempotency-Key پیش‌تر برای سفارش دیگری ثبت شده است. برای سفارش جدید یک کلید تازه بفرستید.",
                        statusCode: StatusCodes.Status409Conflict,
                        extensions: new Dictionary<string, object?> { ["code"] = ErrorCodes.IdempotencyKeyReused });
                return Results.Created($"/api/orders/{prior.Id}",
                    new CreateOrderResponse(prior.Id, OrderNumberFormatter.Format(prior.OrderNumber), prior.Status.ToString(), prior.Total, prior.ShippingFee, prior.CurrencyCode));
            }

            return null;
        }
    }
}
