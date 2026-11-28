namespace OnlineShop.Services.Catalog.Features.Seo;

/// <summary>
/// §10: the public origin the catalogue advertises in a sitemap and in a canonical link. It comes
/// from configuration so a staging host can never leak into production URLs.
/// </summary>
public sealed class SeoOptions
{
    public const string SectionName = "Seo";

    /// <summary>The storefront origin, without a trailing slash.</summary>
    public string SiteUrl { get; set; } = "https://hobootein.ir";

    /// <summary>How many URLs one sitemap page holds. A large catalogue is served in pages.</summary>
    public int SitemapPageSize { get; set; } = 5000;

    /// <summary>The fewest characters a search token must have before it is used to find a similar product.</summary>
    public int MinimumSearchTokenLength { get; set; } = 3;
}
