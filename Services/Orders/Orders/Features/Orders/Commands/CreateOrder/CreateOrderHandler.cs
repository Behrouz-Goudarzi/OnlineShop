using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Orders.Domain.Orders;
using System.Security.Claims;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.ValueObjects;
namespace OnlineShop.Services.Orders.Features.Orders.Commands.CreateOrder;
internal static class CreateOrderHandler
{
    internal static async Task<IResult> HandleAsync(CreateOrderRequest request, HttpRequest httpRequest, IOrdersDbContext db, ClaimsPrincipal principal, IProductSnapshotReader products, IPaymentChannelSnapshotReader paymentChannels, IShippingQuoteReader shippingQuotes, IInventoryReservationService reservations, Currency currency, CancellationToken cancellationToken)
    {
        var idempotencyKey = httpRequest.Headers["Idempotency-Key"].FirstOrDefault()?.Trim();
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 128)
            return Results.Problem("هدر Idempotency-Key الزامی و حداکثر ۱۲۸ کاراکتر است.", statusCode: StatusCodes.Status400BadRequest);
        var customerId = Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var parsedCustomerId)
            ? parsedCustomerId
            : (Guid?)null;
        var prior = await db.Query<Order>().Where(x => x.IdempotencyKey == idempotencyKey).Select(x => new { x.Id, x.CustomerId, x.Status, x.Total, x.ShippingFee, x.Currency }).FirstOrDefaultAsync(cancellationToken);
        if (prior is not null)
        {
            if (prior.CustomerId != customerId && !principal.IsInRole("BackOffice") && !principal.IsInRole("Admin")) return Results.Forbid();
            return Results.Created($"/api/orders/{prior.Id.Value}", new CreateOrderResponse(prior.Id.Value, prior.Status.ToString(), prior.Total, prior.ShippingFee, prior.Currency.Code));
        }
        var customerName = principal.FindFirstValue(ClaimTypes.Email) ?? request.CustomerName;
        var order = Order.Create(customerId, customerName, currency);
        order.SetIdempotencyKey(idempotencyKey);
        var snapshots = await products.GetManyAsync(request.Lines.Select(line => line.ProductId).Distinct().ToArray(), cancellationToken);
        var productsById = snapshots.ToDictionary(product => product.ProductId);
        foreach (var line in request.Lines)
        {
            if (!productsById.TryGetValue(line.ProductId, out var product))
                return Results.Problem("یکی از کالاها پیدا نشد یا برای فروش در دسترس نیست.", statusCode: StatusCodes.Status400BadRequest);
            if (product.MinimumQuantity <= 0 || product.Increment <= 0 || product.MaximumQuantity < product.MinimumQuantity
                || line.Quantity != decimal.Truncate(line.Quantity)
                || line.Quantity < product.MinimumQuantity || line.Quantity > product.MaximumQuantity
                || (line.Quantity - product.MinimumQuantity) % product.Increment != 0)
                return Results.Problem($"مقدار سفارش «{product.Name}» با حداقل، گام یا سقف مجاز فروش سازگار نیست.", statusCode: StatusCodes.Status400BadRequest);

            var discount = (product.DiscountTiers ?? []).OrderByDescending(x => x.MinimumQuantity).FirstOrDefault(x => line.Quantity >= x.MinimumQuantity)?.Percentage ?? 0;
            order.AddLine(CatalogProductId.From(product.ProductId), product.Name, product.UnitPrice, line.Quantity, discount);
        }
        // The channel lives in Payments, so its existence is cross-context data, not an Order invariant.
        // Checking it here keeps an unpayable order from ever being written.
        if (request.PaymentChannelId.HasValue)
        {
            var channel = await paymentChannels.GetAsync(request.PaymentChannelId.Value, cancellationToken);
            if (channel is null || !channel.IsActive)
                return Results.Problem("کانال پرداخت انتخاب‌شده وجود ندارد یا غیرفعال است.", statusCode: StatusCodes.Status400BadRequest);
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
            order.SetShipping(methodId, zoneId, request.DeliverySlotId, shippingFee.Value);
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
            // The unique database index is the final arbiter when identical keys race.
            var replay = await db.Query<Order>().Where(x => x.IdempotencyKey == idempotencyKey)
                .Select(x => new { x.Id, x.CustomerId, x.Status, x.Total, x.ShippingFee, x.Currency }).FirstOrDefaultAsync(cancellationToken);
            if (replay is null) throw;
            if (replay.CustomerId != customerId && !principal.IsInRole("BackOffice") && !principal.IsInRole("Admin")) return Results.Forbid();
            return Results.Created($"/api/orders/{replay.Id.Value}", new CreateOrderResponse(replay.Id.Value, replay.Status.ToString(), replay.Total, replay.ShippingFee, replay.Currency.Code));
        }
        return Results.Created($"/api/orders/{order.Id.Value}", new CreateOrderResponse(order.Id.Value, order.Status.ToString(), order.Total, order.ShippingFee, order.Currency.Code));
    }
}
