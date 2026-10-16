using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.ChangeProductPrice;


internal static class ChangeProductPriceHandler
{
    internal static async Task<IResult> HandleAsync(
        Guid productId, ChangeProductPriceRequest request, ICatalogDbContext db, CancellationToken cancellationToken)
    {
        var product = await db.Set<Product>()
            .FirstOrDefaultAsync(item => item.Id == new ProductId(productId), cancellationToken)
            ?? throw new KeyNotFoundException("محصول موردنظر پیدا نشد.");

        product.ChangePrice(request.Price, request.Reason ?? "تغییر قیمت");
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new ChangeProductPriceResponse(product.Id.Value, product.PricingPolicy.PricePerUnit));
    }
}
