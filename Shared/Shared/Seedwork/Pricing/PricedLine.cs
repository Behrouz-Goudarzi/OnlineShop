namespace OnlineShop.Shared.Seedwork.Pricing;

/// <summary>
/// A fully priced line. All amounts are whole Rial (D-01) and <see cref="Net"/> is tax-inclusive
/// when the shop is configured that way (D-04).
/// </summary>
public sealed record PricedLine(
    Guid ProductId,
    string Name,
    decimal UnitPrice,
    decimal Quantity,
    bool ByWeight,
    decimal Gross,
    decimal Discount,
    decimal OrderDiscount,
    decimal Net,
    decimal TaxRate,
    decimal Tax,
    decimal? ExpectedUnitPrice,
    bool PriceChanged)
{
    /// <summary>Everything taken off this line: the quantity-tier discount plus its share of an order discount.</summary>
    public decimal TotalDiscount => Discount + OrderDiscount;
}
