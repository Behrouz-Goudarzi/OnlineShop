namespace OnlineShop.Services.Orders.Features.Orders.Commands.CreateOrder;
internal sealed record CreateOrderResponse(Guid Id, string Status, decimal Total, decimal ShippingFee, string Currency);
