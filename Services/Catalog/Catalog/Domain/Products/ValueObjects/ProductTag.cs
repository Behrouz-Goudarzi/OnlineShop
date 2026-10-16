using System.Text;
using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Catalog.Domain.Products.ValueObjects;

/// <summary>Normalized product descriptor used for discovery, search and automated similarity.</summary>
internal sealed class ProductTag : ValueObject
{
    private ProductTag(string value) => Value = value;
    public string Value { get; }

    public static ProductTag Create(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        var source = value.Trim().ToLowerInvariant();
        var builder = new StringBuilder(source.Length);
        var previousSeparator = false;

        foreach (var character in source)
        {
            if (char.IsLetterOrDigit(character)) { builder.Append(character); previousSeparator = false; }
            else if ((char.IsWhiteSpace(character) || character is '-' or '_') && builder.Length > 0 && !previousSeparator)
            { builder.Append('-'); previousSeparator = true; }
            else if (!char.IsWhiteSpace(character))
                throw new ArgumentException("Product tag contains unsupported characters.", nameof(value));
        }

        var tag = builder.ToString().Trim('-');
        if (tag.Length is < 2 or > 64)
            throw new ArgumentOutOfRangeException(nameof(value), "Product tag must be between 2 and 64 characters.");
        return new ProductTag(tag);
    }

    protected override IEnumerable<object?> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value;
}
