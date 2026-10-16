using FluentValidation;
namespace OnlineShop.Services.Orders.Features.Orders.Commands.CreateOrder;
internal sealed class CreateOrderValidator : AbstractValidator<CreateOrderRequest>
{
    public CreateOrderValidator()
    {
        RuleFor(x => x.CustomerName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.PaymentChannelId).NotEmpty().When(x => x.Confirm);
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line => { line.RuleFor(x => x.ProductId).NotEmpty(); line.RuleFor(x => x.ProductName).NotEmpty().MaximumLength(200); line.RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0); line.RuleFor(x => x.Quantity).GreaterThan(0); });
    }
}
