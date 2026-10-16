using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.AddDiscountPolicy;

internal sealed class AddDiscountPolicyValidator : AbstractValidator<AddDiscountPolicyRequest>
{
    public AddDiscountPolicyValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(200);
        RuleFor(request => request.Kind).Must(value => value is "General" or "Campaign" or "Seasonal");
        RuleFor(request => request.Type).Must(value => value is "Percentage" or "FixedAmount");
        RuleFor(request => request.Value).GreaterThan(0);
        RuleFor(request => request.EndsAt).GreaterThan(request => request.StartsAt).When(request => request.EndsAt.HasValue);
        RuleFor(request => request.MinimumQuantity).GreaterThan(0).When(request => request.MinimumQuantity.HasValue);
    }
}
