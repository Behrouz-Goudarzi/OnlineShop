using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.Enumerations;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Services.Catalog.Features.Products.Commands.CreateProduct;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.AddDiscountPolicy;

internal static class AddDiscountPolicyHandler
{
    internal static async Task<IResult> HandleAsync(Guid productId, AddDiscountPolicyRequest request,
        ICatalogDbContext db, CancellationToken cancellationToken)
    {
        var product = await db.Set<Product>().FirstOrDefaultAsync(item => item.Id == new ProductId(productId), cancellationToken)
            ?? throw new KeyNotFoundException("محصول موردنظر پیدا نشد.");
        var kind = request.Kind switch
        {
            "General" => DiscountPolicyKind.General,
            "Campaign" => DiscountPolicyKind.Campaign,
            "Seasonal" => DiscountPolicyKind.Seasonal,
            _ => throw new ArgumentException("نوع تخفیف معتبر نیست.")
        };
        var type = request.Type == "Percentage" ? DiscountType.Percentage : DiscountType.FixedAmount;
        var policyId = product.AddDiscountPolicy(request.Name, kind, type, request.Value, request.StartsAt,
            request.EndsAt, request.MinimumQuantity, request.Priority, request.IsStackable);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/catalog/products/{productId}/discount-policies/{policyId.Value}",
            new AddDiscountPolicyResponse(productId, policyId.Value));
    }
}
