using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Pricing.Domain;

/// <summary>
/// The single server-side implementation of D-01 to D-04 and D-11. The cart quote, the checkout
/// and the order snapshot all call this, so the number the customer sees is the number charged.
/// Money is whole Rial (D-01) and every rounding is half-up.
/// </summary>
public static class PricingCalculator
{
    /// <summary>
    /// Prices a set of lines and returns the full breakdown.
    /// <paramref name="shippingFee"/> is the fee before the free-shipping threshold is applied;
    /// <paramref name="orderDiscount"/> is an order-level discount (coupon or manual) that is
    /// spread across lines in proportion.
    /// </summary>
    public static CartQuoteResult Quote(
        IReadOnlyList<PricingLineInput> lines,
        PricingOptions options,
        string currency = "IRR",
        decimal shippingFee = 0,
        decimal orderDiscount = 0)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(options);
        if (lines.Count == 0)
            throw DomainException.Invalid(ErrorCodes.RequestInvalid, "برای محاسبهٔ قیمت، حداقل یک کالا لازم است.");
        if (shippingFee < 0)
            throw DomainException.Invalid(ErrorCodes.RequestInvalid, "هزینهٔ ارسال نمی‌تواند منفی باشد.");
        if (orderDiscount < 0)
            throw DomainException.Invalid(ErrorCodes.RequestInvalid, "تخفیف سفارش نمی‌تواند منفی باشد.");

        var priced = new List<PricedLine>(lines.Count);
        foreach (var line in lines)
            priced.Add(PriceLine(line, options));

        var subtotal = priced.Sum(line => line.Gross);
        var lineDiscount = priced.Sum(line => line.Discount);

        // D-01: an order-level discount is spread in proportion to the net of each line; whatever
        // rounding leaves over goes to the last line that still has room, so the sum is exact.
        var cappedOrderDiscount = Math.Min(orderDiscount, Math.Max(0, subtotal - lineDiscount));
        var allocations = AllocateOrderDiscount(priced, cappedOrderDiscount);
        for (var index = 0; index < priced.Count; index++)
        {
            if (allocations[index] == 0) continue;
            var line = priced[index];
            var net = Math.Max(0, line.Net - allocations[index]);
            priced[index] = line with
            {
                OrderDiscount = allocations[index],
                Net = net,
                Tax = TaxFor(net, line.TaxRate, options)
            };
        }

        var netSubtotal = priced.Sum(line => line.Net);
        var shipping = options.FreeShippingThreshold > 0 && netSubtotal >= options.FreeShippingThreshold
            ? 0m
            : shippingFee;
        var total = Math.Max(0, netSubtotal + shipping);

        var warnings = new List<string>();
        foreach (var line in priced.Where(line => line.PriceChanged))
            warnings.Add($"قیمت «{line.Name}» از {line.ExpectedUnitPrice:0} به {line.UnitPrice:0} ریال تغییر کرده است.");

        return new CartQuoteResult(
            priced,
            subtotal,
            lineDiscount,
            cappedOrderDiscount,
            lineDiscount + cappedOrderDiscount,
            shipping,
            priced.Sum(line => line.Tax),
            total,
            currency,
            options.PricesIncludeTax,
            warnings);
    }

    /// <summary>
    /// D-02: the quantity-tier percentage that applies to a line, shared by the cart, the quote
    /// and the order so all three agree on the automatic promotion.
    /// </summary>
    public static decimal TierPercent(decimal quantity, IReadOnlyList<CatalogQuantityDiscountTier>? tiers) =>
        tiers is null || tiers.Count == 0
            ? 0
            : tiers.OrderByDescending(tier => tier.MinimumQuantity)
                .FirstOrDefault(tier => quantity >= tier.MinimumQuantity)?.Percentage ?? 0;

    private static PricedLine PriceLine(PricingLineInput line, PricingOptions options)
    {
        if (line.ProductId == Guid.Empty)
            throw DomainException.Invalid(ErrorCodes.RequestInvalid, "شناسهٔ محصول معتبر نیست.");
        if (line.UnitPrice <= 0)
            throw DomainException.Invalid(ErrorCodes.PricingPriceChanged, $"قیمت «{line.Name}» معتبر نیست.");

        ValidateQuantity(line, options);

        var gross = Round(line.UnitPrice * line.Quantity);
        var percent = TierPercent(line.Quantity, line.DiscountTiers);
        var discount = Round(gross * percent / 100m);
        var net = Math.Max(0, gross - discount);

        // D-02: a line never drops below its configured floor, even after an aggressive promotion.
        if (options.MinimumLineTotal > 0 && net < options.MinimumLineTotal)
        {
            net = Math.Min(gross, options.MinimumLineTotal);
            discount = gross - net;
        }

        var taxRate = options.ResolveTaxRate(line.CategoryTaxRate);
        var expected = line.ExpectedUnitPrice;
        var changed = options.RepriceOnCheckout && expected.HasValue && Round(expected.Value) != Round(line.UnitPrice);

        return new PricedLine(
            line.ProductId,
            line.Name,
            line.UnitPrice,
            line.Quantity,
            line.ByWeight,
            gross,
            discount,
            0,
            net,
            taxRate,
            TaxFor(net, taxRate, options),
            expected,
            changed);
    }

    /// <summary>
    /// D-04: prices are tax-inclusive, so the tax part of a net amount is net × rate ÷ (1 + rate).
    /// </summary>
    private static decimal TaxFor(decimal net, decimal rate, PricingOptions options)
    {
        if (!options.PricesIncludeTax || rate <= 0 || net <= 0) return 0;
        return Round(net * rate / (1 + rate));
    }

    private static void ValidateQuantity(PricingLineInput line, PricingOptions options)
    {
        var quantity = line.Quantity;
        if (quantity < 1 || quantity != decimal.Truncate(quantity))
            throw DomainException.Invalid(ErrorCodes.CartQuantityInvalid,
                $"مقدار «{line.Name}» باید یک عدد صحیح مثبت باشد.");

        var minimum = line.MinimumQuantity > 0 ? line.MinimumQuantity : 1;
        var increment = line.Increment > 0 ? line.Increment : 1;
        var maximum = line.MaximumQuantity > 0 ? line.MaximumQuantity : decimal.MaxValue;
        if (options.MaxQuantityPerOrder > 0)
            maximum = Math.Min(maximum, options.MaxQuantityPerOrder);

        if (quantity < minimum || quantity > maximum || (quantity - minimum) % increment != 0)
            throw DomainException.Invalid(ErrorCodes.CartQuantityInvalid,
                $"مقدار «{line.Name}» با حداقل، گام یا سقف مجاز فروش سازگار نیست.");
    }

    private static decimal[] AllocateOrderDiscount(IReadOnlyList<PricedLine> lines, decimal amount)
    {
        var allocations = new decimal[lines.Count];
        if (amount <= 0) return allocations;

        var eligible = lines.Sum(line => line.Net);
        if (eligible <= 0) return allocations;

        // Proportional shares for every line but the last; the last line takes the rounding
        // remainder so the sum of allocations is exactly the requested discount (D-01).
        var remaining = amount;
        for (var index = 0; index < lines.Count; index++)
        {
            var share = index == lines.Count - 1
                ? remaining
                : Math.Min(Round(amount * lines[index].Net / eligible), remaining);
            share = Math.Min(share, lines[index].Net);
            allocations[index] = share;
            remaining -= share;
        }

        // If the last line had no room for the remainder, walk backwards through the lines.
        for (var index = lines.Count - 1; index >= 0 && remaining > 0; index--)
        {
            var capacity = lines[index].Net - allocations[index];
            if (capacity <= 0) continue;
            var extra = Math.Min(capacity, remaining);
            allocations[index] += extra;
            remaining -= extra;
        }

        return allocations;
    }

    private static decimal Round(decimal value) => decimal.Round(value, 0, MidpointRounding.AwayFromZero);
}
