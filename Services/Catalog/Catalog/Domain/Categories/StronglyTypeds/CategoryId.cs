using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Catalog.Domain.Categories.StronglyTypeds;

internal readonly record struct CategoryId(Guid Value) : IStronglyTypedId<Guid>, IComparable<CategoryId>
{
    public static CategoryId Empty => new(Guid.Empty);
    public static CategoryId New() => new(Guid.NewGuid());
    public bool IsEmpty => Value == Guid.Empty;
    public int CompareTo(CategoryId other) => Value.CompareTo(other.Value);
    public static explicit operator Guid(CategoryId id) => id.Value;
    public static explicit operator CategoryId(Guid value) => new(value);
    public static CategoryId Parse(string value) => Guid.TryParse(value, out var id)
        ? new(id) : throw new FormatException($"'{value}' is not a valid category identifier.");
    public static bool TryParse(string? value, out CategoryId categoryId)
    {
        var success = Guid.TryParse(value, out var id);
        categoryId = success ? new(id) : Empty;
        return success;
    }
}
