using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;

namespace OnlineShop.Services.Orders.Features.Orders;

/// <summary>
/// One projection for every place that needs an order's money. <see cref="Order.Total"/> is a
/// computed property over the line collection, so projecting it directly makes EF evaluate it
/// client-side on an order whose lines were never loaded — which silently reports a total of
/// "shipping minus discount". This expression keeps the arithmetic in SQL and in one place, so the
/// list, the idempotent replay and the order detail can never disagree (D-01).
/// </summary>
internal sealed record OrderSummaryRow(
    Guid Id,
    long OrderNumber,
    Guid? CustomerId,
    string CustomerName,
    DateTimeOffset CreatedAt,
    int StatusType,
    decimal Total,
    int LineCount,
    Guid? PaymentChannelId,
    Guid? ShippingMethodId,
    Guid? ShippingZoneId,
    Guid? DeliverySlotId,
    decimal ShippingFee,
    string CurrencyCode,
    string? RequestFingerprint)
{
    internal OrderStatus Status => (OrderStatus)StatusType;
}

internal static class OrderSummaryQuery
{
    internal static IQueryable<OrderSummaryRow> SelectSummary(this IQueryable<Order> query) =>
        query.Select(x => new OrderSummaryRow(
            x.Id.Value,
            x.OrderNumber,
            x.CustomerId,
            x.CustomerName,
            x.CreatedAt,
            (int)x.Status,
            x.Lines.Sum(line => decimal.Round(line.UnitPrice * line.Quantity, 0)
                                - decimal.Round(decimal.Round(line.UnitPrice * line.Quantity, 0) * line.DiscountPercent / 100m, 0))
                - x.OrderDiscount + x.ShippingFee,
            x.Lines.Count,
            x.PaymentChannelId.HasValue ? x.PaymentChannelId.Value.Value : null,
            x.ShippingMethodId,
            x.ShippingZoneId,
            x.DeliverySlotId,
            x.ShippingFee,
            x.Currency.Code,
            x.RequestFingerprint));
}
