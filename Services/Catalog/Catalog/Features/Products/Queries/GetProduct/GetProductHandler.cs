using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.Enumerations;
using OnlineShop.Services.Catalog.Features.Products.Queries.GetProducts;
using OnlineShop.Shared.Seedwork.Database;
using OnlineShop.Shared.Seedwork.ValueObjects;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Catalog.Features.Products.Queries.GetProduct;

internal static class GetProductHandler
{
    internal static async Task<IResult> HandlePublicAsync(
        Guid productId,
        ICatalogDbContext db,
        IStockAvailabilityReader stock,
        CancellationToken cancellationToken)
    {
        var product = await db.Query<Product>()
            .AsNoTracking()
            .Include(item => item.Images)
            .Include(item => item.BundleItems)
            .FirstOrDefaultAsync(item => item.Id == new Domain.Products.StronglyTypeds.ProductId(productId) && item.Status == ProductStatus.Published, cancellationToken);

        if (product is null) return Results.NotFound();

        var availability = await stock.GetAsync(product.Id.Value, cancellationToken);

        // Compare strongly typed ids directly: EF cannot translate a projection of the converted value.
        var bundleIds = product.BundleItems.Select(item => item.ProductId).ToArray();
        var bundleProducts = (await db.Query<Product>().AsNoTracking()
            .Where(item => bundleIds.Contains(item.Id))
            .Select(item => new { Id = item.Id.Value, item.Name, Unit = item.SalesUnit.Title })
            .ToListAsync(cancellationToken))
            .ToDictionary(item => item.Id);

        return Results.Ok(new PublicProductResponse(
            product.Id.Value,
            product.Name,
            product.Description,
            product.CategoryId.HasValue ? product.CategoryId.Value.Value.ToString() : "",
            product.SalesUnit.Title,
            product.SalesUnit == SalesUnit.Gram ? product.PricingPolicy.PricePerUnit * 1000 : product.PricingPolicy.PricePerUnit,
             Currency.TOM.Code,
            (product.Images.FirstOrDefault(image => image.IsDefault) ?? product.Images.OrderBy(image => image.DisplayOrder).FirstOrDefault())?.Url ?? "",
            new ProductQuantityData(
                product.SalesUnit == SalesUnit.Gram,
                (int)product.PricingPolicy.MinimumOrderQuantity,
                (int)product.PricingPolicy.OrderIncrement,
                product.SalesUnit == SalesUnit.Gram ? 100000 : 9999,
                product.PricingPolicy.DiscountTiers.Select(tier => new ProductDiscountData((int)tier.MinimumQuantity, tier.Percentage)).ToArray()),
            product.SalesUnit.Name,
            product.SalesUnit.Title,
            product.PricingPolicy.PricePerUnit,
            product.SalesUnit == SalesUnit.Gram ? product.PricingPolicy.PricePerUnit * 1000 : null,
            product.PricingPolicy.MinimumOrderQuantity,
             product.PricingPolicy.OrderIncrement,
             product.Images.OrderBy(image => image.DisplayOrder).Select(image => new ProductImageItem(image.Id.Value, image.Url, image.AlternativeText, image.DisplayOrder, image.IsDefault)).ToArray(),
             product.BundleItems.Select(item => bundleProducts.TryGetValue(item.ProductId.Value, out var component)
                 ? new BundleItemItem(item.ProductId.Value, item.Quantity, component.Name, component.Unit)
                 : new BundleItemItem(item.ProductId.Value, item.Quantity)).ToArray(),
             availability.Available > 0,
             availability.Available,
             product.Slug));
    }

    internal static async Task<IResult> HandleAsync(
        Guid productId,
        ICatalogDbContext db,
        IStockAvailabilityReader stock,
        CancellationToken cancellationToken)
    {
        var product = await db.Query<Product>()
            .AsNoTracking()
            .Include(item => item.Images)
            .Include(item => item.BundleItems)
            .Include(item => item.RelatedProducts)
            .Include(item => item.PriceHistory)
            .Include(item => item.DiscountPolicies)
            .FirstOrDefaultAsync(item => item.Id==new Domain.Products.StronglyTypeds.ProductId( productId), cancellationToken);

        if (product is null) return Results.NotFound();

        var availability = await stock.GetAsync(product.Id.Value, cancellationToken);

        var response = new GetProductResponse(
            product.Id.Value,
            product.Name,
            product.Description,
            product.CategoryId.HasValue ? product.CategoryId.Value.Value.ToString() : "",
            product.SalesUnit.Title,
             product.SalesUnit == SalesUnit.Gram ? product.PricingPolicy.PricePerUnit * 1000 : product.PricingPolicy.PricePerUnit,
            Currency.TOM.Code,
            product.Images.OrderBy(image => image.DisplayOrder).Select(image => image.Url).FirstOrDefault() ?? "",
             product.Status == ProductStatus.Published,
            null,
            null,
            new ProductQuantityData(
                 product.SalesUnit == SalesUnit.Gram,
                (int)product.PricingPolicy.MinimumOrderQuantity,
                (int)product.PricingPolicy.OrderIncrement,
                 product.SalesUnit == SalesUnit.Gram ? 100000 : 9999,
                product.PricingPolicy.DiscountTiers.Select(tier => new ProductDiscountData(
                    (int)tier.MinimumQuantity, tier.Percentage)).ToArray()),
            product.SalesUnit.Name,
            product.SalesUnit.Title,
            product.PricingPolicy.PricePerUnit,
             product.SalesUnit == SalesUnit.Gram ? product.PricingPolicy.PricePerUnit * 1000 : null,
            product.PricingPolicy.MinimumOrderQuantity,
            product.PricingPolicy.OrderIncrement,
            product.Status.Name,
            product.Status.Title,
            product.PricingPolicy.DiscountTiers.Select(tier => new DiscountTierItem(tier.MinimumQuantity, tier.Percentage)).ToArray(),
            product.Images.OrderBy(image => image.DisplayOrder).Select(image => new ProductImageItem(
                image.Id.Value, image.Url, image.AlternativeText, image.DisplayOrder, image.IsDefault)).ToArray(),
            product.BundleItems.Select(item => new BundleItemItem(item.ProductId.Value, item.Quantity)).ToArray(),
            product.Tags.Select(tag => tag.Value).ToArray(),
            product.RelatedProducts.OrderBy(item => item.DisplayOrder).Select(item => new RelatedProductItem(
                item.Id, item.ProductId.Value, item.Kind.Name, item.DisplayOrder)).ToArray(),
            product.PriceHistory.OrderByDescending(history => history.EffectiveFrom).Select(history => new PriceHistoryItem(
                history.SalesUnit.Name, history.PricePerUnit, history.EffectiveFrom, history.EffectiveTo, history.Reason)).ToArray(),
            product.DiscountPolicies.Select(policy => new DiscountPolicyItem(
                policy.Id.Value, policy.Name, policy.Kind.Name, policy.Type.Name, policy.Value,
                policy.MinimumQuantity, policy.StartsAt, policy.EndsAt, policy.Priority, policy.IsStackable)).ToArray(),
            availability.Available,
            product.NonReturnable,
            product.Slug,
            product.Sku,
            product.Brand,
            product.SeoTitle,
            product.SeoDescription,
            product.CanonicalUrl);

        return Results.Ok(response);
    }
}
