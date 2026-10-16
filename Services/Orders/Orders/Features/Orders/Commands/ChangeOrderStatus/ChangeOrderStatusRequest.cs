using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
namespace OnlineShop.Services.Orders.Features.Orders.Commands.ChangeOrderStatus;
internal sealed record ChangeOrderStatusRequest(OrderStatus Status);
