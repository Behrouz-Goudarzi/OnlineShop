namespace OnlineShop.Shared.Seedwork.Pricing;

/// <summary>
/// The full breakdown the storefront renders and the order snapshot is built from.
/// <see cref="Total"/> is what the customer pays.
/// </summary>
public sealed record CartQuoteResult(
    IReadOnlyList<PricedLine> Lines,
    decimal Subtotal,
    decimal LineDiscount,
    decimal OrderDiscount,
    decimal Discount,
    decimal Shipping,
    decimal Tax,
    decimal Total,
    string Currency,
    bool PricesIncludeTax,
    IReadOnlyList<string> Warnings);
