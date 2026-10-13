using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Commands.ChangeProductPrice;


internal static class ChangeProductPriceHandler
{
    internal static async Task<IResult> HandleAsync(
        Guid productId, ChangeProductPriceRequest request, IWriteDbContext db, CancellationToken cancellationToken)
    {
        var product = await db.Set<Product>()
            .FirstOrDefaultAsync(item => item.Id == new ProductId(productId), cancellationToken)
            ?? throw new KeyNotFoundException("Ù…Ø­ØµÙˆÙ„ Ù…ÙˆØ±Ø¯Ù†Ø¸Ø± Ù¾ÛŒØ¯Ø§ Ù†Ø´Ø¯.");

        product.ChangePrice(request.Price, request.Reason ?? "ØªØºÛŒÛŒØ± Ù‚ÛŒÙ…Øª");
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new ChangeProductPriceResponse(product.Id.Value, product.PricingPolicy.PricePerUnit));
    }
}
