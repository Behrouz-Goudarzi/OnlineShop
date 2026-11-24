using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.AddBundleItem;

internal static class AddBundleItemHandler
{
    internal static async Task<IResult> HandleAsync(
        Guid productId, AddBundleItemRequest request, ICatalogDbContext db, CancellationToken cancellationToken)
    {
        var product = await db.Set<Product>()
            .FirstOrDefaultAsync(item => item.Id == new ProductId(productId), cancellationToken)
            ?? throw new KeyNotFoundException("محصول موردنظر پیدا نشد.");

        if (request.ComponentProductId == Guid.Empty)
            throw new ArgumentException("شناسهٔ محصول تشکیل‌دهندهٔ پکیج معتبر نیست.", nameof(request));
        if (request.ComponentProductId == productId)
            throw new InvalidOperationException("A bundle cannot contain itself.");
        var componentExists = await db.Query<Product>().AsNoTracking()
            .AnyAsync(item => item.Id == new ProductId(request.ComponentProductId), cancellationToken);
        if (!componentExists) throw new KeyNotFoundException("محصول تشکیل‌دهندهٔ پکیج پیدا نشد.");

        product.AddBundleItem(new ProductId(request.ComponentProductId), request.Quantity);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/catalog/products/{productId}/bundle-items",
            new AddBundleItemResponse(productId, request.ComponentProductId, request.Quantity));
    }
}
