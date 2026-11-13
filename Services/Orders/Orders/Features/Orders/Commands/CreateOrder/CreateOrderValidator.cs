using FluentValidation;
namespace OnlineShop.Services.Orders.Features.Orders.Commands.CreateOrder;
internal sealed class CreateOrderValidator : AbstractValidator<CreateOrderRequest>
{
    public CreateOrderValidator()
    {
        RuleFor(x => x.CustomerName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.PaymentChannelId).NotEmpty().When(x => x.Confirm);
        RuleFor(x => x.Lines).Cascade(CascadeMode.Stop)
            .NotNull()
            .NotEmpty()
            .Must(lines => lines.Count <= 100).WithMessage("در هر سفارش حداکثر ۱۰۰ ردیف کالا مجاز است.")
            .Must(lines => lines.Select(line => line.ProductId).Distinct().Count() == lines.Count)
            .WithMessage("هر کالا فقط یک بار در سفارش ثبت شود.");
        RuleFor(x => x.ShippingFee).GreaterThanOrEqualTo(0);
        RuleForEach(x => x.Lines).ChildRules(line => { line.RuleFor(x => x.ProductId).NotEmpty(); line.RuleFor(x => x.Quantity).GreaterThan(0); });
    }
}
