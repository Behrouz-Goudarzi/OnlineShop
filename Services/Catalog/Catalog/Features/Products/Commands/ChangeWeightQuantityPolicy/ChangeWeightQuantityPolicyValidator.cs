using FluentValidation;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.ChangeWeightQuantityPolicy;

internal sealed class ChangeWeightQuantityPolicyValidator : AbstractValidator<ChangeWeightQuantityPolicyRequest>
{
    public ChangeWeightQuantityPolicyValidator()
    {
        RuleFor(request => request.DefaultWeightGrams).GreaterThan(0).LessThanOrEqualTo(100000);
        RuleFor(request => request.WeightStepGrams).GreaterThan(0).LessThanOrEqualTo(100000);
        RuleFor(request => request).Must(request => request.DefaultWeightGrams + request.WeightStepGrams <= 100000)
            .WithMessage("وزن پیش‌فرض به‌علاوهٔ یک گام نباید از ۱۰۰۰۰۰ گرم بیشتر شود.");
    }
}
