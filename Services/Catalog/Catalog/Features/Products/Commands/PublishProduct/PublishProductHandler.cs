using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.Enumerations;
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

        if (product.Status == ProductStatus.Archived)
            return Results.Problem("محصول بایگانی‌شده قابل انتشار نیست؛ برای فروش دوباره یک محصول جدید بسازید.",
                statusCode: StatusCodes.Status409Conflict);

        if (!product.CategoryId.HasValue || !await db.Query<Category>().AnyAsync(
                category => category.Id == product.CategoryId.Value && category.IsActive,
                cancellationToken))
            return Results.Problem("دستهٔ محصول موجود یا فعال نیست؛ ابتدا یک دستهٔ فعال برای محصول انتخاب کنید.",
                statusCode: StatusCodes.Status400BadRequest);

        if (product.DefaultImage is null || string.IsNullOrWhiteSpace(product.DefaultImage.AlternativeText))
            return Results.Problem("برای انتشار، محصول به یک تصویر اصلی با متن جایگزین نیاز دارد. تصویر را در بخش تصاویر محصول اضافه کنید.",
                statusCode: StatusCodes.Status400BadRequest);

        if (product.PricingPolicy.PricePerUnit <= 0)
            return Results.Problem("قیمت محصول باید بزرگ‌تر از صفر باشد.",
                statusCode: StatusCodes.Status400BadRequest);

        if (product.SalesUnit == SalesUnit.Bundle && product.BundleItems.Count == 0)
            return Results.Problem("پکیج باید پیش از انتشار حداقل یک قلم داشته باشد.",
                statusCode: StatusCodes.Status400BadRequest);

        try
        {
            product.Publish();
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(exception.Message, statusCode: StatusCodes.Status409Conflict);
        }

        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new PublishProductResponse(product.Id.Value, product.Status.Name));
    }
}
