using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Services.Catalog.Domain.Categories;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.PublishProduct;


internal static class PublishProductHandler
{
    internal static async Task<IResult> HandleAsync(Guid productId, ICatalogDbContext db, CancellationToken cancellationToken)
    {
        var product = await db.Set<Product>()
            .Include(item => item.Images)
            .Include(item => item.BundleItems)
            .FirstOrDefaultAsync(item => item.Id == new ProductId(productId), cancellationToken)
            ?? throw new KeyNotFoundException("محصول موردنظر پیدا نشد.");
        if (!product.CategoryId.HasValue || !await db.Query<Category>().AnyAsync(
                category => category.Id == product.CategoryId.Value && category.IsActive,
                cancellationToken))
            return Results.Problem("دستهٔ محصول موجود یا فعال نیست.", statusCode: StatusCodes.Status400BadRequest);
        product.Publish();
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new PublishProductResponse(product.Id.Value, product.Status.Name));
    }
}
