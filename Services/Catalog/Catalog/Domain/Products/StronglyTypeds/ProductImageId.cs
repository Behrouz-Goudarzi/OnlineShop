using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;

internal readonly record struct ProductImageId(Guid Value) : IStronglyTypedId<Guid>, IComparable<ProductImageId>
{
    public static ProductImageId Empty => new(Guid.Empty);
    public static ProductImageId New() => new(Guid.NewGuid());
    public bool IsEmpty => Value == Guid.Empty;
    public int CompareTo(ProductImageId other) => Value.CompareTo(other.Value);

    public static explicit operator Guid(ProductImageId id) => id.Value;
    public static explicit operator ProductImageId(Guid value) => new(value);
}
