using OnlineShop.Shared.Kernel;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Catalog.Domain.Products.Enumerations;

namespace OnlineShop.Services.Catalog.Domain.Products.ValueObjects;

/// <summary>Prices a product by weight, piece, package, or bundle with tiered discounts.</summary>
internal sealed class QuantityPricingPolicy : ValueObject
{
    private readonly List<QuantityDiscountTier> _discountTiers = [];

    private QuantityPricingPolicy(
        SalesUnit salesUnit,
        decimal pricePerUnit,
        decimal minimumOrderQuantity,
        decimal orderIncrement)
    {
        SalesUnit = salesUnit;
        PricePerUnit = Guard.Positive(pricePerUnit, nameof(pricePerUnit));
        MinimumOrderQuantity = Guard.Positive(minimumOrderQuantity, nameof(minimumOrderQuantity));
        OrderIncrement = Guard.Positive(orderIncrement, nameof(orderIncrement));
    }

    public SalesUnit SalesUnit { get; }
    public decimal PricePerUnit { get; }
    public decimal MinimumOrderQuantity { get; }
    public decimal OrderIncrement { get; }
    public int? DefaultWeightGrams => SalesUnit == SalesUnit.Gram ? decimal.ToInt32(MinimumOrderQuantity) : null;
    public int? WeightStepGrams => SalesUnit == SalesUnit.Gram ? decimal.ToInt32(OrderIncrement) : null;
    public IReadOnlyCollection<QuantityDiscountTier> DiscountTiers => _discountTiers;

    public static QuantityPricingPolicy ByWeight(
        decimal pricePerKilogram,
        decimal minimumOrderGrams = 100,
        decimal orderIncrementGrams = 100,
        IEnumerable<QuantityDiscountTier>? discountTiers = null)
    {
        if (minimumOrderGrams != decimal.Truncate(minimumOrderGrams))
            throw new ArgumentOutOfRangeException(nameof(minimumOrderGrams), "Default weight must be a whole number of grams.");
        if (orderIncrementGrams != decimal.Truncate(orderIncrementGrams))
            throw new ArgumentOutOfRangeException(nameof(orderIncrementGrams), "Weight step must be a whole number of grams.");
        if (minimumOrderGrams + orderIncrementGrams > 100000)
            throw new ArgumentOutOfRangeException(nameof(orderIncrementGrams), "Default weight plus one step must not exceed 100000 grams.");

        var policy = new QuantityPricingPolicy(SalesUnit.Gram,
            Guard.Positive(pricePerKilogram, nameof(pricePerKilogram)) / 1000,
            minimumOrderGrams, orderIncrementGrams);
        policy.AddDiscountTiers(discountTiers);
        return policy;
    }

    public static QuantityPricingPolicy ByUnit(
        SalesUnit salesUnit,
        decimal pricePerUnit,
        decimal minimumOrderQuantity = 1,
        decimal orderIncrement = 1,
        IEnumerable<QuantityDiscountTier>? discountTiers = null)
    {
        if (salesUnit == SalesUnit.Gram || salesUnit == SalesUnit.Bundle)
            throw new ArgumentException("Use ByWeight for grams and ByBundle for bundles.", nameof(salesUnit));

        var policy = new QuantityPricingPolicy(salesUnit, pricePerUnit, minimumOrderQuantity, orderIncrement);
        policy.AddDiscountTiers(discountTiers);
        return policy;
    }

    public static QuantityPricingPolicy ByBundle(
        decimal pricePerBundle,
        IEnumerable<QuantityDiscountTier>? discountTiers = null)
    {
        var policy = new QuantityPricingPolicy(SalesUnit.Bundle, pricePerBundle, 1, 1);
        policy.AddDiscountTiers(discountTiers);
        return policy;
    }

    private void AddDiscountTiers(IEnumerable<QuantityDiscountTier>? tiers)
    {
        var ordered = (tiers ?? []).OrderBy(tier => tier.MinimumQuantity).ToArray();
        if (ordered.Any(tier => tier.MinimumQuantity < MinimumOrderQuantity))
            throw new ArgumentException("A quantity discount cannot start below the minimum order quantity.", nameof(tiers));
        if (ordered.Select(tier => tier.MinimumQuantity).Distinct().Count() != ordered.Length)
            throw new ArgumentException("Quantity discount thresholds must be unique.", nameof(tiers));

        for (var index = 1; index < ordered.Length; index++)
        {
            if (ordered[index].Percentage < ordered[index - 1].Percentage)
                throw new ArgumentException("A larger quantity cannot receive a smaller discount.", nameof(tiers));
        }

        _discountTiers.AddRange(ordered.OrderByDescending(tier => tier.MinimumQuantity));
    }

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
