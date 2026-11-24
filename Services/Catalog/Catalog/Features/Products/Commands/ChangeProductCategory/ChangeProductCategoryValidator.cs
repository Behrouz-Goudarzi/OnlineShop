using FluentValidation;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.ChangeProductCategory;

internal sealed class ChangeProductCategoryValidator : AbstractValidator<ChangeProductCategoryRequest>
{
    public ChangeProductCategoryValidator() =>
        RuleFor(request => request.CategoryId).NotEqual(Guid.Empty)
            .When(request => request.CategoryId.HasValue)
            .WithMessage("شناسهٔ دسته‌بندی معتبر نیست.");
}
