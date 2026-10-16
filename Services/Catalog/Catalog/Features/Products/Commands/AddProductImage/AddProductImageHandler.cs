using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.AddProductImage;


internal static class AddProductImageHandler
{
    internal static async Task<IResult> HandleAsync(
        Guid productId, AddProductImageRequest request, ICatalogDbContext db, CancellationToken cancellationToken)
    {
        var product = await db.Set<Product>()
            .FirstOrDefaultAsync(item => item.Id == new ProductId(productId), cancellationToken)
            ?? throw new KeyNotFoundException("محصول موردنظر پیدا نشد.");

        var imageId = product.AddImage(request.Url, request.AlternativeText, request.IsDefault);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/catalog/products/{productId}/images/{imageId.Value}",
            new AddProductImageResponse(productId, imageId.Value, product.DefaultImage?.Id == imageId));
    }
}
