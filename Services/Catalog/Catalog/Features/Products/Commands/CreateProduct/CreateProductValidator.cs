using FluentValidation;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.CreateProduct;

internal sealed class CreateProductValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(200);
        RuleFor(request => request.Description).NotEmpty().MaximumLength(4000);
        RuleFor(request => request.CategoryId).NotEmpty();
        RuleFor(request => request.SalesUnit).Must(unit =>
            unit is "Gram" or "Piece" or "Package" or "Bundle");
        RuleFor(request => request.Price).GreaterThan(0);
        RuleFor(request => request.MinimumQuantity).GreaterThan(0);
        RuleFor(request => request.QuantityIncrement).GreaterThan(0);
        RuleForEach(request => request.QuantityDiscounts)
            .ChildRules(tier =>
            {
                tier.RuleFor(item => item.MinimumQuantity).GreaterThan(0);
                tier.RuleFor(item => item.Percentage).InclusiveBetween(0, 100);
            });
    }
}
