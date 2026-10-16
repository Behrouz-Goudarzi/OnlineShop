namespace OnlineShop.Services.Orders.Features.Orders.Commands.CreateOrder;
internal sealed record CreateOrderRequest(string CustomerName, Guid? PaymentChannelId, IReadOnlyList<OrderLineRequest> Lines, bool Confirm = false);
internal sealed record OrderLineRequest(Guid ProductId, string ProductName, decimal UnitPrice, decimal Quantity);
