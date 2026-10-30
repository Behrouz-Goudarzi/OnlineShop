using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.ChangeWeightQuantityPolicy;

internal static class ChangeWeightQuantityPolicyHandler
{
    internal static async Task<IResult> HandleAsync(Guid productId, ChangeWeightQuantityPolicyRequest request,
        ICatalogDbContext db, CancellationToken cancellationToken)
    {
        var product = await db.Set<Product>()
            .FirstOrDefaultAsync(item => item.Id == new ProductId(productId), cancellationToken)
            ?? throw new KeyNotFoundException("محصول موردنظر پیدا نشد.");

        product.ChangeWeightQuantityPolicy(request.DefaultWeightGrams, request.WeightStepGrams);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new { product.Id.Value, product.PricingPolicy.DefaultWeightGrams, product.PricingPolicy.WeightStepGrams });
    }
}
