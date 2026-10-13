using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Services.Catalog.Domain.Products.ValueObjects;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Commands.ChangeDiscountTiers;


internal static class ChangeDiscountTiersHandler
{
    internal static async Task<IResult> HandleAsync(Guid productId, ChangeDiscountTiersRequest request,
        IWriteDbContext db, CancellationToken cancellationToken)
    {
        var product = await db.Set<Product>().FirstOrDefaultAsync(item => item.Id == new ProductId(productId), cancellationToken)
            ?? throw new KeyNotFoundException("Ù…Ø­ØµÙˆÙ„ Ù…ÙˆØ±Ø¯Ù†Ø¸Ø± Ù¾ÛŒØ¯Ø§ Ù†Ø´Ø¯.");
        product.ChangeDiscountTiers(request.Tiers.Select(tier =>
            QuantityDiscountTier.Create(tier.MinimumQuantity, tier.Percentage)));
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new ChangeDiscountTiersResponse(productId, request.Tiers.Count));
    }
}
