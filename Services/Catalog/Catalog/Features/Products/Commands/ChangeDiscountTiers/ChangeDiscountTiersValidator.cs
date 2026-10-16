using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Services.Catalog.Domain.Products.ValueObjects;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.ChangeDiscountTiers;


internal sealed class ChangeDiscountTiersValidator : AbstractValidator<ChangeDiscountTiersRequest>
{
    public ChangeDiscountTiersValidator()
    {
        RuleFor(request => request.Tiers).NotNull();
        RuleForEach(request => request.Tiers).ChildRules(tier =>
        {
            tier.RuleFor(item => item.MinimumQuantity).GreaterThan(0);
            tier.RuleFor(item => item.Percentage).InclusiveBetween(0, 100);
        });
    }
}

