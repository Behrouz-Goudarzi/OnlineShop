using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.ChangeProductPrice;


internal sealed class ChangeProductPriceValidator : AbstractValidator<ChangeProductPriceRequest>
{
    public ChangeProductPriceValidator()
    {
        RuleFor(request => request.Price).GreaterThan(0);
        RuleFor(request => request.Reason).MaximumLength(500);
    }
}

