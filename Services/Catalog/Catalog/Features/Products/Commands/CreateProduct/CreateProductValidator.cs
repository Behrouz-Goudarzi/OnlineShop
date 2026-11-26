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
        When(request => request.SalesUnit == "Gram", () =>
        {
            RuleFor(request => request.MinimumQuantity).GreaterThan(0).LessThanOrEqualTo(100000)
                .Must(value => value == decimal.Truncate(value)).WithMessage("وزن پیش‌فرض باید عدد صحیح گرم باشد.");
            RuleFor(request => request.QuantityIncrement).GreaterThan(0).LessThanOrEqualTo(100000)
                .Must(value => value == decimal.Truncate(value)).WithMessage("گام وزن باید عدد صحیح گرم باشد.")
                .Must((request, step) => request.MinimumQuantity + step <= 100000)
                .WithMessage("وزن پیش‌فرض به‌علاوهٔ یک گام نباید از ۱۰۰۰۰۰ گرم بیشتر شود.");
        });
        RuleForEach(request => request.QuantityDiscounts)
            .ChildRules(tier =>
            {
                tier.RuleFor(item => item.MinimumQuantity).GreaterThan(0);
                tier.RuleFor(item => item.Percentage).InclusiveBetween(0, 100);
            });
        RuleFor(request => request.ImageUrl).MaximumLength(500);
        When(request => !string.IsNullOrWhiteSpace(request.ImageUrl), () =>
            RuleFor(request => request.ImageAlternativeText).NotEmpty().MaximumLength(300)
                .WithMessage("برای تصویر محصول متن جایگزین بنویسید؛ بدون آن انتشار انجام نمی‌شود."));
    }
}
