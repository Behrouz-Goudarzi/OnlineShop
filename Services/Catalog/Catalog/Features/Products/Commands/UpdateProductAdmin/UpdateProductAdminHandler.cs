using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Categories;
using OnlineShop.Services.Catalog.Domain.Categories.StronglyTypeds;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.Enumerations;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Services.Catalog.Domain.Products.ValueObjects;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.UpdateProductAdmin;

internal static class UpdateProductAdminHandler
{
    internal static async Task<IResult> HandleAsync(
        Guid productId, UpdateProductAdminRequest request, ICatalogDbContext db, CancellationToken cancellationToken)
    {
        var product = await db.Set<Product>()
            .FirstOrDefaultAsync(item => item.Id == new ProductId(productId), cancellationToken)
            ?? throw new KeyNotFoundException("محصول موردنظر پیدا نشد.");

        if (product.Status == ProductStatus.Archived)
            return Results.Problem("محصول بایگانی‌شده قابل ویرایش نیست.",
                statusCode: StatusCodes.Status409Conflict);

        if (request.CategoryId is { } categoryId &&
            !await db.Query<Category>().AsNoTracking()
                .AnyAsync(category => category.Id == new CategoryId(categoryId), cancellationToken))
            throw new KeyNotFoundException("دسته‌بندی انتخاب‌شده پیدا نشد.");

        if (product.SalesUnit == SalesUnit.Gram)
        {
            if (request.MinimumQuantity != decimal.Truncate(request.MinimumQuantity) ||
                request.QuantityIncrement != decimal.Truncate(request.QuantityIncrement))
                return Results.Problem("وزن پیش‌فرض و گام افزایش باید گرم صحیح باشند.",
                    statusCode: StatusCodes.Status400BadRequest);

            if (request.MinimumQuantity + request.QuantityIncrement > 100000)
                return Results.Problem("وزن پیش‌فرض به‌علاوهٔ یک گام نباید از ۱۰۰۰۰۰ گرم بیشتر شود.",
                    statusCode: StatusCodes.Status400BadRequest);
        }

        // Tier rules are checked before anything is mutated so a rejected save leaves the product untouched.
        var tiers = (request.QuantityDiscounts ?? []).OrderBy(tier => tier.MinimumQuantity).ToArray();
        var minimumOrder = product.SalesUnit == SalesUnit.Gram
            ? request.MinimumQuantity
            : product.PricingPolicy.MinimumOrderQuantity;
        if (tiers.Select(tier => tier.MinimumQuantity).Distinct().Count() != tiers.Length)
            return Results.Problem("حداقل مقدار پله‌های تخفیف باید یکتا باشد.",
                statusCode: StatusCodes.Status400BadRequest);
        if (tiers.Length > 0 && tiers[0].MinimumQuantity < minimumOrder)
            return Results.Problem("پلهٔ تخفیف نمی‌تواند از حداقل مقدار سفارش کمتر شروع شود.",
                statusCode: StatusCodes.Status400BadRequest);
        for (var index = 1; index < tiers.Length; index++)
        {
            if (tiers[index].Percentage < tiers[index - 1].Percentage)
                return Results.Problem("درصد تخفیف پله‌های بزرگ‌تر نباید از پله‌های کوچک‌تر کمتر باشد.",
                    statusCode: StatusCodes.Status400BadRequest);
        }

        product.UpdateDetails(request.Name, request.Description);

        if (request.CategoryId is { } nextCategoryId)
        {
            if (!product.CategoryId.HasValue || product.CategoryId.Value.Value != nextCategoryId)
                product.ChangeCategory(new CategoryId(nextCategoryId));
        }
        else if (product.CategoryId.HasValue)
        {
            product.RemoveCategory();
        }

        // The editor works with the price the customer sees: per kilogram for weighed goods, per unit otherwise.
        var currentPrice = product.SalesUnit == SalesUnit.Gram
            ? product.PricingPolicy.PricePerKilogram
            : product.PricingPolicy.PricePerUnit;
        if (currentPrice != request.Price)
            product.ChangePrice(request.Price, "ویرایش از پنل مدیریت");

        if (product.SalesUnit == SalesUnit.Gram &&
            (product.PricingPolicy.MinimumOrderQuantity != request.MinimumQuantity ||
             product.PricingPolicy.OrderIncrement != request.QuantityIncrement))
            product.ChangeWeightQuantityPolicy(
                decimal.ToInt32(request.MinimumQuantity), decimal.ToInt32(request.QuantityIncrement));

        product.ChangeDiscountTiers(tiers.Select(tier =>
            QuantityDiscountTier.Create(tier.MinimumQuantity, tier.Percentage)));
        product.SetReturnPolicy(request.NonReturnable);

        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new UpdateProductAdminResponse(product.Id.Value, product.Status.Name));
    }
}
