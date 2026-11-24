using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Categories;
using OnlineShop.Services.Catalog.Domain.Categories.StronglyTypeds;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.ChangeProductCategory;

internal static class ChangeProductCategoryHandler
{
    internal static async Task<IResult> HandleAsync(
        Guid productId, ChangeProductCategoryRequest request, ICatalogDbContext db, CancellationToken cancellationToken)
    {
        var product = await db.Set<Product>()
            .FirstOrDefaultAsync(item => item.Id == new ProductId(productId), cancellationToken)
            ?? throw new KeyNotFoundException("محصول موردنظر پیدا نشد.");

        if (request.CategoryId is { } categoryId)
        {
            var exists = await db.Query<Category>().AsNoTracking()
                .AnyAsync(category => category.Id == new CategoryId(categoryId), cancellationToken);
            if (!exists) throw new KeyNotFoundException("دسته‌بندی موردنظر پیدا نشد.");

            product.ChangeCategory(new CategoryId(categoryId));
        }
        else
        {
            product.RemoveCategory();
        }

        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new ChangeProductCategoryResponse(product.Id.Value,
            product.CategoryId.HasValue ? product.CategoryId.Value.Value : null));
    }
}
