namespace OnlineShop.Storefront.Components.UI;

/// <summary>
/// Resolves stored media paths against the API origin for the Blazor host. The storefront uses the
/// same rule in <c>src/lib/site.ts</c>; absolute URLs pass through untouched.
/// </summary>
public static class SfMedia
{
    /// <summary>Public API origin, set once at startup by the host that renders the images.</summary>
    public static string? BaseUrl { get; set; }

    public static string Resolve(string? url)
    {
        var value = url?.Trim();
        if (string.IsNullOrEmpty(value)) return string.Empty;
        if (!value.StartsWith('/')) return value;
        var baseUrl = (BaseUrl ?? string.Empty).TrimEnd('/');
        return baseUrl.Length == 0 ? value : $"{baseUrl}{value}";
    }
}
