using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.SetDefaultProductImage;


internal static class SetDefaultProductImageHandler
{
    internal static async Task<IResult> HandleAsync(Guid productId, Guid imageId, ICatalogDbContext db, CancellationToken cancellationToken)
    {
        var product = await db.Set<Product>().FirstOrDefaultAsync(item => item.Id == new ProductId(productId), cancellationToken)
            ?? throw new KeyNotFoundException("محصول موردنظر پیدا نشد.");
        product.SetDefaultImage(new ProductImageId(imageId));
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new SetDefaultProductImageResponse(productId, imageId));
    }
}
