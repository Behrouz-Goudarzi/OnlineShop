using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.RemoveRelatedProduct;

internal static class RemoveRelatedProductEndpoint
{
    internal static IEndpointRouteBuilder MapRemoveRelatedProductEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapDelete("/api/catalog/products/{productId:guid}/related-products/{relatedProductId:guid}", async (Guid productId, Guid relatedProductId, ICatalogDbContext db, CancellationToken ct) =>
        {
            var product = await db.Set<Product>().FirstOrDefaultAsync(item => item.Id == new ProductId(productId), ct) ?? throw new KeyNotFoundException("Product not found.");
            product.RemoveRelatedProduct(relatedProductId);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).WithName("RemoveCatalogRelatedProduct");
        return endpoints;
    }
}
