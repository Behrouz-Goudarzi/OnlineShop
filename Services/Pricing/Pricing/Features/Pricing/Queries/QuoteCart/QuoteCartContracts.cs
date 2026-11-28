namespace OnlineShop.Services.Pricing.Features.Pricing.Queries.QuoteCart;

/// <summary>
/// The client sends product ids and quantities only. Prices, discounts and tax are always
/// resolved on the server from the catalog (D-11). <c>ExpectedUnitPrice</c> is optional and is
/// used only to warn the customer that a price changed since they added the item.
/// </summary>
public sealed record QuoteCartRequest(
    IReadOnlyList<QuoteCartItem> Items,
    Guid? ShippingZoneId = null,
    Guid? ShippingMethodId = null,
    Guid? DeliverySlotId = null);

public sealed record QuoteCartItem(Guid ProductId, decimal Quantity, decimal? ExpectedUnitPrice = null);

internal sealed record QuoteCartResponse(
    IReadOnlyList<QuoteLineResponse> Lines,
    decimal Subtotal,
    decimal Discount,
    decimal Shipping,
    decimal Tax,
    decimal Total,
    string Currency,
    bool PricesIncludeTax,
    IReadOnlyList<string> Warnings);

internal sealed record QuoteLineResponse(
    string ProductId,
    string Name,
    decimal UnitPrice,
    decimal Quantity,
    bool ByWeight,
    decimal Gross,
    decimal Discount,
    decimal Net,
    decimal Tax,
    decimal TaxRate,
    bool PriceChanged);
