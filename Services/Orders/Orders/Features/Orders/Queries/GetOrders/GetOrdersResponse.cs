namespace OnlineShop.Services.Orders.Features.Orders.Queries.GetOrders;
internal sealed record OrderPage(IReadOnlyList<OrderListItem> Items, int Page, int PageSize, int TotalCount);
internal sealed record OrderListItem(Guid Id, string OrderNumber, string CustomerName, DateTimeOffset CreatedAt, string Status, decimal Total, int LineCount, Guid? PaymentChannelId,
    Guid? ShippingMethodId, Guid? ShippingZoneId, Guid? DeliverySlotId, decimal ShippingFee, string Currency);
