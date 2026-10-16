using OnlineShop.Shared.Kernel;
using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Inventory.Domain.Shared.ValueObjects;

/// <summary>Quantity is kept in the product's base unit (piece or gram) to avoid floating stock drift.</summary>
internal sealed class InventoryQuantity : ValueObject
{
    private InventoryQuantity(decimal value) => Value = value;
    public decimal Value { get; }
    public static InventoryQuantity Positive(decimal value) => new(Guard.Positive(value, nameof(value)));
    public static InventoryQuantity Zero { get; } = new(0);
    public static InventoryQuantity FromNonNegative(decimal value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        return new InventoryQuantity(value);
    }
    public static InventoryQuantity operator +(InventoryQuantity left, InventoryQuantity right) => FromNonNegative(left.Value + right.Value);
    public static InventoryQuantity operator -(InventoryQuantity left, InventoryQuantity right) => FromNonNegative(left.Value - right.Value);
    protected override IEnumerable<object?> GetEqualityComponents() { yield return Value; }
}
