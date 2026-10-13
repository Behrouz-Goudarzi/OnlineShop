using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;

internal readonly record struct ProductPriceHistoryId(Guid Value) : IStronglyTypedId<Guid>, IComparable<ProductPriceHistoryId>
{
    public static ProductPriceHistoryId New() => new(Guid.NewGuid());
    public int CompareTo(ProductPriceHistoryId other) => Value.CompareTo(other.Value);
    public static explicit operator Guid(ProductPriceHistoryId id) => id.Value;
    public static explicit operator ProductPriceHistoryId(Guid value) => new(value);
}
