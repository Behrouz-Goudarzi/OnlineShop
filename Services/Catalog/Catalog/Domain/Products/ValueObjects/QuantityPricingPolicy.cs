using OnlineShop.Shared.Kernel;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Catalog.Domain.Products.Enumerations;

namespace OnlineShop.Services.Catalog.Domain.Products.ValueObjects;

/// <summary>Prices a product by weight, piece, package, or bundle with tiered discounts.</summary>
internal sealed class QuantityPricingPolicy : ValueObject
{
    private readonly IReadOnlyCollection<QuantityDiscountTier> _discountTiers;

    private QuantityPricingPolicy(
        SalesUnit salesUnit,
        decimal pricePerUnit,
        decimal minimumOrderQuantity,
        decimal orderIncrement,
        IEnumerable<QuantityDiscountTier> discountTiers)
    {
        SalesUnit = salesUnit;
        PricePerUnit = Guard.Positive(pricePerUnit, nameof(pricePerUnit));
        MinimumOrderQuantity = Guard.Positive(minimumOrderQuantity, nameof(minimumOrderQuantity));
        OrderIncrement = Guard.Positive(orderIncrement, nameof(orderIncrement));
        _discountTiers = discountTiers.OrderByDescending(tier => tier.MinimumQuantity).ToArray();
    }

    public SalesUnit SalesUnit { get; }
    public decimal PricePerUnit { get; }
    public decimal MinimumOrderQuantity { get; }
    public decimal OrderIncrement { get; }
    public IReadOnlyCollection<QuantityDiscountTier> DiscountTiers => _discountTiers;

    public static QuantityPricingPolicy ByWeight(
        decimal pricePerKilogram,
        decimal minimumOrderGrams = 100,
        decimal orderIncrementGrams = 100,
        IEnumerable<QuantityDiscountTier>? discountTiers = null) =>
        new(SalesUnit.Gram, Guard.Positive(pricePerKilogram, nameof(pricePerKilogram)) / 1000,
            minimumOrderGrams, orderIncrementGrams, discountTiers ?? []);

    public static QuantityPricingPolicy ByUnit(
        SalesUnit salesUnit,
        decimal pricePerUnit,
        decimal minimumOrderQuantity = 1,
        decimal orderIncrement = 1,
        IEnumerable<QuantityDiscountTier>? discountTiers = null)
    {
        if (salesUnit == SalesUnit.Gram || salesUnit == SalesUnit.Bundle)
            throw new ArgumentException("Use ByWeight for grams and ByBundle for bundles.", nameof(salesUnit));

        return new(salesUnit, pricePerUnit, minimumOrderQuantity, orderIncrement, discountTiers ?? []);
    }

    public static QuantityPricingPolicy ByBundle(
        decimal pricePerBundle,
        IEnumerable<QuantityDiscountTier>? discountTiers = null) =>
        new(SalesUnit.Bundle, pricePerBundle, 1, 1, discountTiers ?? []);

    public decimal PriceFor(decimal quantity)
    {
        if (quantity < MinimumOrderQuantity)
            throw new InvalidOperationException($"Minimum order quantity is {MinimumOrderQuantity} {SalesUnit}.");

        var extraQuantity = quantity - MinimumOrderQuantity;
        if (extraQuantity % OrderIncrement != 0)
            throw new InvalidOperationException($"Quantity must be ordered in increments of {OrderIncrement}.");

        var discount = DiscountTiers.FirstOrDefault(tier => quantity >= tier.MinimumQuantity)?.Percentage ?? 0;
        var gross = quantity * PricePerUnit;
        return decimal.Round(gross * (1 - discount / 100), 2, MidpointRounding.AwayFromZero);
    }

    public decimal PricePerKilogram => SalesUnit == SalesUnit.Gram ? PricePerUnit * 1000 : 0;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return SalesUnit;
        yield return PricePerUnit;
        yield return MinimumOrderQuantity;
        yield return OrderIncrement;
        foreach (var tier in DiscountTiers)
            yield return tier;
    }
}
