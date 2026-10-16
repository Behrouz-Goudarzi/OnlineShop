using FluentValidation;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
namespace OnlineShop.Services.Orders.Features.Orders.Commands.ChangeOrderStatus;
internal sealed class ChangeOrderStatusValidator : AbstractValidator<ChangeOrderStatusRequest> { public ChangeOrderStatusValidator() => RuleFor(x => x.Status).IsInEnum().NotEqual(OrderStatus.Draft); }
