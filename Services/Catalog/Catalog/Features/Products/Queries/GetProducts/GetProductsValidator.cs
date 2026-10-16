using FluentValidation;

namespace OnlineShop.Services.Catalog.Features.Products.Queries.GetProducts;

internal sealed class GetProductsValidator : AbstractValidator<GetProductsRequest>
{
    public GetProductsValidator()
    {
        RuleFor(request => request.Page).GreaterThanOrEqualTo(1);
        RuleFor(request => request.PageSize).InclusiveBetween(1, 100);
    }
}
