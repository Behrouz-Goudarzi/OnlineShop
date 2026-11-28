using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Errors;
using OnlineShop.Shared.Seedwork.Pricing;

namespace OnlineShop.Services.Cart.Features.Cart.Queries.QuoteCart;

/// <summary>
/// Turns client-supplied product ids and quantities into a priced quote. Prices, discounts and
/// tax always come from the catalog snapshot, never from the request (D-11).
/// </summary>
internal static class CartQuoteBuilder
{
    internal static async Task<(IReadOnlyList<PricingLineInput> Lines, IReadOnlyList<CatalogProductSnapshot> Products)> BuildLinesAsync(
        IReadOnlyList<QuoteCartItem> items, IProductSnapshotReader products, CancellationToken cancellationToken)
    {
        if (items is null || items.Count == 0)
            throw DomainException.Invalid(ErrorCodes.RequestInvalid, "برای محاسبهٔ قیمت، حداقل یک کالا لازم است.");

        var productIds = items.Select(item => item.ProductId).Distinct().ToArray();
        var snapshots = await products.GetManyAsync(productIds, cancellationToken);
        var byId = snapshots.ToDictionary(snapshot => snapshot.ProductId);

        var lines = new List<PricingLineInput>(items.Count);
        foreach (var item in items)
        {
            if (!byId.TryGetValue(item.ProductId, out var product))
                throw DomainException.Invalid(ErrorCodes.CartProductUnavailable,
                    "یکی از کالاهای سبد خرید پیدا نشد یا برای فروش در دسترس نیست.");

            lines.Add(new PricingLineInput(
                product.ProductId,
                product.Name,
                product.UnitPrice,
                item.Quantity,
                product.ByWeight,
                product.MinimumQuantity,
                product.Increment,
                product.MaximumQuantity,
                product.DiscountTiers,
                null,
                item.ExpectedUnitPrice));
        }

        return (lines, snapshots);
    }

    /// <summary>
    /// Prices the lines. Shipping is quoted from the discounted subtotal, so the first pass finds
    /// that number and the second pass produces the final breakdown with the real fee.
    /// </summary>
    internal static async Task<CartQuoteResult> QuoteAsync(
        IReadOnlyList<PricingLineInput> lines,
        PricingOptions options,
        string currency,
        IShippingQuoteReader shippingQuotes,
        Guid? zoneId,
        Guid? methodId,
        Guid? deliverySlotId,
        decimal orderDiscount,
        CancellationToken cancellationToken)
    {
        var preliminary = PricingCalculator.Quote(lines, options, currency, 0, orderDiscount);
        var shippingFee = 0m;
        if (zoneId is { } zone && methodId is { } method)
        {
            var fee = await shippingQuotes.GetFeeAsync(
                preliminary.Subtotal - preliminary.Discount, zone, method, deliverySlotId, cancellationToken);
            if (!fee.HasValue)
                throw DomainException.Invalid(ErrorCodes.ShippingZoneIncomplete,
                    "روش ارسال یا منطقهٔ انتخاب‌شده فعال یا معتبر نیست.");
            shippingFee = fee.Value;
        }

        return PricingCalculator.Quote(lines, options, currency, shippingFee, orderDiscount);
    }
}
