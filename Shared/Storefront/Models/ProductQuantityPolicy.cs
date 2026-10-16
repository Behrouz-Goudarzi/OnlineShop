using System.Text.Json.Serialization;

namespace OnlineShop.Storefront.Models;

/// <summary>Quantity is whole grams for weighted products, otherwise whole sale units.
/// Product.Price is per kilogram for weighted products, otherwise per sale unit.</summary>
public sealed record ProductQuantityPolicy(bool ByWeight = false, int MinimumQuantity = 1,
    int Step = 1, int MaximumQuantity = 99, IReadOnlyList<ProductDiscountTier>? DiscountTiers = null)
{
    public static ProductQuantityPolicy Each { get; } = new();
    [JsonIgnore] public IReadOnlyList<ProductDiscountTier> Tiers => DiscountTiers ?? [];
    public bool IsValidQuantity(int quantity) => MinimumQuantity > 0 && Step > 0 && MaximumQuantity >= MinimumQuantity
        && quantity >= MinimumQuantity && quantity <= MaximumQuantity && (quantity - MinimumQuantity) % Step == 0;
    public ProductPriceQuote Quote(decimal price, int quantity)
    {
        if (price < 0 || !IsValidQuantity(quantity)) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity is outside the permitted minimum, step or maximum.");
        var tiers = Tiers.OrderBy(t => t.MinimumQuantity).ToArray();
        if (tiers.Any(t => !IsValidQuantity(t.MinimumQuantity) || t.Percent is < 0 or > 100)
            || tiers.Select(t => t.MinimumQuantity).Distinct().Count() != tiers.Length
            || tiers.Zip(tiers.Skip(1)).Any(p => p.First.Percent > p.Second.Percent))
            throw new ArgumentException("Discount thresholds must be unique valid quantities, with nondecreasing percentages.");
        var percent = tiers.LastOrDefault(t => quantity >= t.MinimumQuantity)?.Percent ?? 0;
        var gross = decimal.Round(price * quantity / (ByWeight ? 1000m : 1m), 2, MidpointRounding.AwayFromZero);
        var total = decimal.Round(gross * (1 - percent / 100m), 2, MidpointRounding.AwayFromZero);
        return new(gross, gross - total, total, percent, decimal.Round(price * (1 - percent / 100m), 2, MidpointRounding.AwayFromZero));
    }
}
public sealed record ProductDiscountTier(int MinimumQuantity, decimal Percent);
public sealed record ProductPriceQuote(decimal Gross, decimal Discount, decimal Total, decimal Percent, decimal EffectiveUnitPrice);
