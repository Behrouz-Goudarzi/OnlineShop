using OnlineShop.Services.Catalog.Domain.Products.ValueObjects;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.CreateProduct;

internal sealed record CreateProductRequest(
    string Name,
    string Description,
    Guid CategoryId,
    string SalesUnit,
    decimal Price,
    decimal MinimumQuantity = 100,
    decimal QuantityIncrement = 100,
    IReadOnlyCollection<DiscountTierRequest>? QuantityDiscounts = null,
    IReadOnlyCollection<BundleItemRequest>? BundleItems = null,
    string? ImageUrl = null,
    string? ImageAlternativeText = null);

internal sealed record DiscountTierRequest(decimal MinimumQuantity, decimal Percentage);
internal sealed record BundleItemRequest(Guid ProductId, decimal Quantity);
