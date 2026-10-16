using OnlineShop.Shared.Kernel;
using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Catalog.Domain.Categories.ValueObjects;

/// <summary>Image metadata owned by the category aggregate.</summary>
internal sealed class CategoryImage : ValueObject
{
    private CategoryImage(string url, string alternativeText)
    {
        Url = url;
        AlternativeText = alternativeText;
    }

    public string Url { get; }
    public string AlternativeText { get; }

    public static CategoryImage Create(string url, string alternativeText)
    {
        var normalizedUrl = Guard.NotEmpty(url, nameof(url));
        if (normalizedUrl.Length > 2048)
            throw new ArgumentOutOfRangeException(nameof(url), "Category image URL cannot exceed 2048 characters.");

        var normalizedAlternativeText = Guard.NotEmpty(alternativeText, nameof(alternativeText));
        if (normalizedAlternativeText.Length > 500)
            throw new ArgumentOutOfRangeException(nameof(alternativeText), "Category image alternative text cannot exceed 500 characters.");

        return new CategoryImage(normalizedUrl, normalizedAlternativeText);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Url;
        yield return AlternativeText;
    }
}
