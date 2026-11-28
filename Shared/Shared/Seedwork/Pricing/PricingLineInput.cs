using OnlineShop.Shared.Contracts;

namespace OnlineShop.Shared.Seedwork.Pricing;

/// <summary>
/// One cart line as the server sees it. Prices always come from the catalog snapshot, never from
/// the client; <see cref="ExpectedUnitPrice"/> is only used to detect a price change (D-11).
/// </summary>
public sealed record PricingLineInput(
    Guid ProductId,
    string Name,
    decimal UnitPrice,
    decimal Quantity,
    bool ByWeight,
    decimal MinimumQuantity,
    decimal Increment,
    decimal MaximumQuantity,
    IReadOnlyList<CatalogQuantityDiscountTier>? DiscountTiers = null,
    decimal? CategoryTaxRate = null,
    decimal? ExpectedUnitPrice = null);
