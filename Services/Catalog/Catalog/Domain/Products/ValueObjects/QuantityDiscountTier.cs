using OnlineShop.Shared.Kernel;
using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Catalog.Domain.Products.ValueObjects;

internal sealed class QuantityDiscountTier : ValueObject
{
    private QuantityDiscountTier(decimal minimumQuantity, decimal percentage)
    {
        MinimumQuantity = Guard.Positive(minimumQuantity, nameof(minimumQuantity));
        if (percentage is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(percentage), "Discount percentage must be between 0 and 100.");

        Percentage = percentage;
    }

    public decimal MinimumQuantity { get; }
    public decimal Percentage { get; }

    public static QuantityDiscountTier Create(decimal minimumQuantity, decimal percentage) =>
        new(minimumQuantity, percentage);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return MinimumQuantity;
        yield return Percentage;
    }
}
