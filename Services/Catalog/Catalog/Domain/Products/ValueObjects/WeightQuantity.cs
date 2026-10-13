using OnlineShop.Shared.Kernel;
using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Catalog.Domain.Products.ValueObjects;

/// <summary>Represents a weight in grams. The catalog uses grams as its canonical unit.</summary>
internal sealed class WeightQuantity : ValueObject
{
    private WeightQuantity(decimal grams) => Grams = grams;

    public decimal Grams { get; }

    public static WeightQuantity FromGrams(decimal grams) =>
        new(Guard.Positive(grams, nameof(grams)));

    public static WeightQuantity FromKilograms(decimal kilograms) =>
        new(Guard.Positive(kilograms, nameof(kilograms)) * 1000);

    public decimal InKilograms => Grams / 1000;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Grams;
    }
}
