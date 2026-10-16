using System.Text;
using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Catalog.Domain.Categories.ValueObjects;

/// <summary>Stable, URL-safe category identity. Slug uniqueness is enforced by the repository boundary.</summary>
internal sealed class CategorySlug : ValueObject
{
    private CategorySlug(string value) => Value = value;
    public string Value { get; }

    public static CategorySlug Create(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        var source = value.Trim().ToLowerInvariant();
        var builder = new StringBuilder(source.Length);
        var previousSeparator = false;

        foreach (var character in source)
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
                previousSeparator = false;
            }
            else if (character is '-' or '_' or ' ' && !previousSeparator && builder.Length > 0)
            {
                builder.Append('-');
                previousSeparator = true;
            }
            else if (!char.IsWhiteSpace(character))
            {
                throw new ArgumentException("Category slug contains unsupported characters.", nameof(value));
            }
        }

        var slug = builder.ToString().Trim('-');
        if (slug.Length is < 2 or > 120)
            throw new ArgumentOutOfRangeException(nameof(value), "Category slug must be between 2 and 120 characters.");

        return new CategorySlug(slug);
    }

    protected override IEnumerable<object?> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value;
}
