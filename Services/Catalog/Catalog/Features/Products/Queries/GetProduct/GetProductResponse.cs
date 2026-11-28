using OnlineShop.Services.Catalog.Features.Products.Queries.GetProducts;

namespace OnlineShop.Services.Catalog.Features.Products.Queries.GetProduct;

internal sealed record GetProductResponse(
    Guid Id,
    string Name,
    string Description,
    string CategoryId,
    string Unit,
    decimal Price,
    string Currency,
    string ImageUrl,
    bool Available,
    decimal? OriginalPrice,
    string? Badge,
    ProductQuantityData? QuantityPolicy,
    string SalesUnit,
    string SalesUnitTitle,
    decimal PricePerUnit,
    decimal? PricePerKilogram,
    decimal MinimumOrderQuantity,
    decimal OrderIncrement,
    string Status,
    string StatusTitle,
    IReadOnlyList<DiscountTierItem> QuantityDiscounts,
    IReadOnlyList<ProductImageItem> Images,
    IReadOnlyList<BundleItemItem> BundleItems,
    IReadOnlyList<string> Tags,
    IReadOnlyList<RelatedProductItem> RelatedProducts,
    IReadOnlyList<PriceHistoryItem> PriceHistory,
    IReadOnlyList<DiscountPolicyItem> DiscountPolicies,
    decimal StockQuantity,
    /// <summary>D-06: when true the item is only returnable if defective, wrong or damaged.</summary>
    bool NonReturnable = false,
    /// <summary>§10: the readable address, the stock-keeping unit, the brand and the search fields.</summary>
    string Slug = "",
    string? Sku = null,
    string? Brand = null,
    string? SeoTitle = null,
    string? SeoDescription = null,
    string? CanonicalUrl = null);

internal sealed record DiscountTierItem(decimal MinimumQuantity, decimal Percentage);
internal sealed record ProductImageItem(Guid Id, string Url, string AlternativeText, int DisplayOrder, bool IsDefault);
internal sealed record BundleItemItem(Guid ProductId, decimal Quantity, string? Name = null, string? Unit = null);
internal sealed record RelatedProductItem(Guid Id, Guid ProductId, string Kind, int DisplayOrder);
internal sealed record PriceHistoryItem(string SalesUnit, decimal PricePerUnit, DateTimeOffset EffectiveFrom, DateTimeOffset? EffectiveTo, string Reason);
internal sealed record DiscountPolicyItem(Guid Id, string Name, string Kind, string Type, decimal Value,
    decimal? MinimumQuantity, DateTimeOffset StartsAt, DateTimeOffset? EndsAt, int Priority, bool IsStackable);

internal sealed record PublicProductResponse(
    Guid Id,
    string Name,
    string Description,
    string CategoryId,
    string Unit,
    decimal Price,
    string Currency,
    string ImageUrl,
    ProductQuantityData? QuantityPolicy,
    string SalesUnit,
    string SalesUnitTitle,
    decimal PricePerUnit,
    decimal? PricePerKilogram,
    decimal MinimumOrderQuantity,
    decimal OrderIncrement,
    IReadOnlyList<ProductImageItem> Images,
    IReadOnlyList<BundleItemItem> BundleItems,
    bool Available,
    decimal StockQuantity,
    string Slug = "",
    string? Sku = null,
    string? Brand = null,
    string? SeoTitle = null,
    string? SeoDescription = null,
    string? CanonicalUrl = null);
