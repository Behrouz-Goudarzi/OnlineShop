using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.Enumerations;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.AddRelatedProduct;

internal static class AddRelatedProductEndpoint
{
    internal static IEndpointRouteBuilder MapAddRelatedProductEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/catalog/products/{productId:guid}/related-products", async (Guid productId, AddRelatedProductRequest request, ICatalogDbContext db, CancellationToken ct) =>
        {
            var product = await db.Set<Product>().FirstOrDefaultAsync(item => item.Id == new ProductId(productId), ct) ?? throw new KeyNotFoundException("Product not found.");
            var kind = Enumeration.GetAll<RelatedProductKind>().SingleOrDefault(item => item.Name == request.Kind) ?? throw new ArgumentException("Unsupported related product kind.");
            var relatedExists = await db.Query<Product>().AsNoTracking().AnyAsync(item => item.Id == new ProductId(request.RelatedProductId), ct);
            if (!relatedExists) throw new KeyNotFoundException("Related product not found.");
            var id = product.AddRelatedProduct(new ProductId(request.RelatedProductId), kind, request.DisplayOrder);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/catalog/products/{productId}/related-products/{id}", new { id });
        }).WithName("AddCatalogRelatedProduct");
        return endpoints;
    }
}
