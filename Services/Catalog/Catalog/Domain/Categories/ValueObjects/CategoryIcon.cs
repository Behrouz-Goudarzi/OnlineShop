using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Catalog.Domain.Categories.ValueObjects;

/// <summary>A presentation-agnostic icon key, for example: produce, dairy, warehouse.</summary>
internal sealed class CategoryIcon : ValueObject
{
    private CategoryIcon(string value) => Value = value;
    public string Value { get; }

    public static CategoryIcon Create(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        var icon = value.Trim().ToLowerInvariant();
        if (icon.Length is < 2 or > 64 || icon.Any(character => !char.IsAsciiLetterOrDigit(character) && character != '-'))
            throw new ArgumentException("Category icon must be a lowercase semantic key containing letters, digits, or hyphens.", nameof(value));
        return new CategoryIcon(icon);
    }

    protected override IEnumerable<object?> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value;
}
