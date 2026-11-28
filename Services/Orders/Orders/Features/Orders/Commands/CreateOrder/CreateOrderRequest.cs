namespace OnlineShop.Services.Orders.Features.Orders.Commands.CreateOrder;
internal sealed record CreateOrderRequest(string CustomerName, Guid? PaymentChannelId, IReadOnlyList<OrderLineRequest> Lines, bool Confirm = false,
    Guid? ShippingMethodId = null, Guid? ShippingZoneId = null, Guid? DeliverySlotId = null, DateOnly? DeliveryDate = null, decimal ShippingFee = 0,
    string? CouponCode = null, string? City = null);
internal sealed record OrderLineRequest(Guid ProductId, decimal Quantity);
