using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;

internal readonly record struct ProductId(Guid Value) : IStronglyTypedId<Guid>, IComparable<ProductId>
{
    public static ProductId Empty => new(Guid.Empty);
    public static ProductId New() => new(Guid.NewGuid());

    public bool IsEmpty => Value == Guid.Empty;

    public int CompareTo(ProductId other) => Value.CompareTo(other.Value);

    public static explicit operator Guid(ProductId id) => id.Value;
    public static explicit operator ProductId(Guid value) => new(value);

    public static ProductId Parse(string value) =>
        Guid.TryParse(value, out var guid)
            ? new ProductId(guid)
            : throw new FormatException($"'{value}' is not a valid product identifier.");

    public static bool TryParse(string? value, out ProductId productId)
    {
        var success = Guid.TryParse(value, out var guid);
        productId = success ? new ProductId(guid) : Empty;
        return success;
    }
}
