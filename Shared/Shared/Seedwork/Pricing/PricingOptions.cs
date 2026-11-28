namespace OnlineShop.Shared.Seedwork.Pricing;

/// <summary>
/// Every open pricing decision from <c>docs/business/shared/decisions.md</c> is a configuration
/// value here, so the shop owner can change it without a code change (prompt §0.3).
/// Bound from the <c>Pricing</c> configuration section.
/// </summary>
public sealed class PricingOptions
{
    public const string SectionName = "Pricing";

    /// <summary>D-11: re-price at checkout and tell the customer what changed.</summary>
    public bool RepriceOnCheckout { get; set; } = true;

    /// <summary>D-04: prices on the storefront include tax.</summary>
    public bool PricesIncludeTax { get; set; } = true;

    /// <summary>D-04: default VAT rate as a fraction (0.09 means 9%).</summary>
    public decimal DefaultTaxRate { get; set; }

    /// <summary>D-02: free shipping once the discounted subtotal reaches this amount in Rial. 0 disables it.</summary>
    public decimal FreeShippingThreshold { get; set; }

    /// <summary>D-17: extra per-line cap on top of the catalog maximum. 0 means the catalog maximum alone applies.</summary>
    public int MaxQuantityPerOrder { get; set; }

    /// <summary>D-02: a line may never be discounted below this floor in Rial. 0 disables the floor.</summary>
    public decimal MinimumLineTotal { get; set; }

    /// <summary>D-04: a category-specific rate wins over the default when the catalog supplies one.</summary>
    public decimal ResolveTaxRate(decimal? categoryRate) => categoryRate ?? DefaultTaxRate;
}
