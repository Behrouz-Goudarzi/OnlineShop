using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.ReplaceProductTags;

internal static class ReplaceProductTagsEndpoint
{
    internal static IEndpointRouteBuilder MapReplaceProductTagsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("/api/catalog/products/{productId:guid}/tags", async (Guid productId, ReplaceProductTagsRequest request, ICatalogDbContext db, CancellationToken ct) =>
        {
            var product = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.FirstOrDefaultAsync(db.Set<OnlineShop.Services.Catalog.Domain.Products.Product>(), item => item.Id == new OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds.ProductId(productId), ct)
                ?? throw new KeyNotFoundException("Product not found.");
            product.ReplaceTags(request.Tags);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { productId, Tags = product.Tags.Select(tag => tag.Value) });
        }).WithName("ReplaceCatalogProductTags");
        return endpoints;
    }
}
