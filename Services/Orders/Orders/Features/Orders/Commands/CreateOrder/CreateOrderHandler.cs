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
using OnlineShop.Shared.Seedwork.Pricing;
namespace OnlineShop.Services.Orders.Features.Orders.Commands.CreateOrder;
internal static class CreateOrderHandler
{
    internal static async Task<IResult> HandleAsync(CreateOrderRequest request, HttpRequest httpRequest, IOrdersDbContext db, ClaimsPrincipal principal, IProductSnapshotReader products, IPaymentChannelSnapshotReader paymentChannels, ICashOnDeliveryPolicy cashOnDelivery, IShippingQuoteReader shippingQuotes, IShippingSlotReserver slotCapacity, IInventoryReservationService reservations, ICouponService coupons, IOptions<PricingOptions> pricingOptions, Currency currency, CancellationToken cancellationToken)
    {
        var idempotencyKey = httpRequest.Headers["Idempotency-Key"].FirstOrDefault()?.Trim();
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 128)
            return Results.Problem("هدر Idempotency-Key الزامی و حداکثر ۱۲۸ کاراکتر است.", statusCode: StatusCodes.Status400BadRequest);
        var customerId = Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var parsedCustomerId)
            ? parsedCustomerId
            : (Guid?)null;
        // The summary projection keeps the money arithmetic in SQL: Order.Total is a computed
        // property, so projecting it directly would be evaluated on an order with no loaded lines.
        var prior = await db.Query<Order>().Where(x => x.IdempotencyKey == idempotencyKey)
            .SelectSummary().FirstOrDefaultAsync(cancellationToken);
        if (prior is not null)
        {
            if (prior.CustomerId != customerId && !principal.IsInRole("BackOffice") && !principal.IsInRole("Admin")) return Results.Forbid();
            return Results.Created($"/api/orders/{prior.Id}", new CreateOrderResponse(prior.Id, prior.Status.ToString(), prior.Total, prior.ShippingFee, prior.CurrencyCode));
        }
        var customerName = principal.FindFirstValue(ClaimTypes.Email) ?? request.CustomerName;
        var order = Order.Create(customerId, customerName, currency);
        order.SetIdempotencyKey(idempotencyKey);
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

        // §8: the delivery place is taken before the order is written, with a conditional update, so
        // two checkouts can never take the last place in the same slot. A full slot is a 409 that
        // carries the alternatives, which is exactly what the storefront needs to re-offer them.
        if (request.DeliverySlotId is { } slotId && request.DeliveryDate is { } deliveryDate)
        {
            if (!await slotCapacity.ReserveAsync(slotId, deliveryDate, cancellationToken))
                return Results.Problem(title: "ظ†ط¸ط±غŒظ† ط¯ط± ط§ظ†طھط®ط§ط¨ ط´ظ…ط§ طھع©ظ…غŒظ„ ط´ط¯",
                    detail: "ط¸ط±ظپغŒطھ ط§غŒظ† ط¨ط§ط²ظ‡ظ” طھط­ظˆغŒظ„ ط¯ط± ط§غŒظ† ط±ظˆط² ظ¾ط± ط´ط¯ظ‡ ط§ط³طھط› ط¨ط§ط²ظ‡ظ” ط¯غŒع¯ط±غŒ ط±ط§ ط§ظ†طھط®ط§ط¨ ع©ظ†غŒط¯.",
                    statusCode: StatusCodes.Status409Conflict,
                    extensions: new Dictionary<string, object?> { ["code"] = ErrorCodes.ShippingSlotFull });
        }
        if (request.Confirm) order.Confirm();

        // Stock is held before the order is written. A failure here means the shop cannot ship it,
        // so the customer gets a clear 409 instead of an order that can never be fulfilled.
        if (order.Status == OrderStatus.PendingPayment)
        {
            var reservation = await reservations.ReserveAsync(new InventoryReservationRequest(
                order.Id.Value,
                idempotencyKey,
                order.Lines.Select(line => new InventoryReservationLine(line.ProductId.Value, line.Quantity)).ToArray(),
                order.PaymentExpiresAt ?? DateTimeOffset.UtcNow.AddMinutes(20)), cancellationToken);
            if (!reservation.Succeeded)
                return Results.Problem(reservation.FailureReason ?? "موجودی کافی برای تکمیل سفارش وجود ندارد.",
                    statusCode: StatusCodes.Status409Conflict);
        }

        db.Set<Order>().Add(order);
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException)
        {
            await reservations.ReleaseAsync(order.Id.Value, "order-save-failed", cancellationToken);
            if (order.DeliverySlotId is { } failedSlot && order.DeliveryDate is { } failedDate)
                await slotCapacity.ReleaseAsync(failedSlot, failedDate, cancellationToken);
            // The unique database index is the final arbiter when identical keys race.
            var replay = await db.Query<Order>().Where(x => x.IdempotencyKey == idempotencyKey)
                .SelectSummary().FirstOrDefaultAsync(cancellationToken);
            if (replay is null) throw;
            if (replay.CustomerId != customerId && !principal.IsInRole("BackOffice") && !principal.IsInRole("Admin")) return Results.Forbid();
            return Results.Created($"/api/orders/{replay.Id}", new CreateOrderResponse(replay.Id, replay.Status.ToString(), replay.Total, replay.ShippingFee, replay.CurrencyCode));
        }

        // The redemption row is written only after the order exists, so a failed save leaves no
        // orphan. Usage is not counted until payment succeeds (D-10).
        if (appliedCoupon is { IsValid: true })
            await coupons.ReserveAsync(appliedCoupon.CouponId!.Value, order.Id.Value, customerId,
                appliedCoupon.Discount, cancellationToken);

        return Results.Created($"/api/orders/{order.Id.Value}", new CreateOrderResponse(order.Id.Value, order.Status.ToString(), order.Total, order.ShippingFee, order.Currency.Code));
    }
}
