using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OnlineShop.Services.Catalog.Domain.Categories;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.Enumerations;

namespace OnlineShop.Services.Catalog.Features.Seo.Queries.GetSitemap;

/// <summary>
/// §10: a sitemap built from the live catalogue, not from a file that drifts. Only published products
/// and active categories are listed, the catalogue is paginated so a large shop still gets an answer
/// in one request, and every URL is absolute on the configured public origin. A storefront build can
/// concatenate the pages, and a crawler can read a single page.
/// </summary>
internal static class GetSitemapEndpoint
{
    internal static IEndpointRouteBuilder MapGetSitemapEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/seo/sitemap.xml", HandleAsync).WithName("GetCatalogSitemap").AllowAnonymous();
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(ICatalogDbContext db, IOptions<SeoOptions> options,
        HttpResponse response, int? page, int? pageSize, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var baseUrl = settings.SiteUrl.TrimEnd('/');
        var size = Math.Clamp(pageSize ?? settings.SitemapPageSize, 1, 50_000);
        var index = Math.Max(1, page ?? 1);
        var skip = (index - 1) * size;

        var productCount = await db.Query<Product>()
            .CountAsync(product => product.Status == ProductStatus.Published, cancellationToken);
        var categoryCount = await db.Query<Category>()
            .CountAsync(category => category.IsActive, cancellationToken);

        var products = await db.Query<Product>().AsNoTracking()
            .Where(product => product.Status == ProductStatus.Published)
            .OrderBy(product => product.Name)
            .Skip(skip).Take(size)
            .Select(product => new SitemapEntry(product.Id.Value.ToString(), product.Slug))
            .ToListAsync(cancellationToken);

        // Categories are a short list; they belong to the first page so a crawler sees the shop map
        // immediately and the remaining pages walk the (potentially large) product catalogue.
        var categories = index == 1
            ? await db.Query<Category>().AsNoTracking()
                .Where(category => category.IsActive)
                .OrderBy(category => category.Name)
                .Take(size)
                .Select(category => new SitemapEntry(category.Id.Value.ToString(), category.Slug.Value))
                .ToListAsync(cancellationToken)
            : [];

        var total = productCount + categoryCount;
        response.Headers["X-Total-Count"] = total.ToString(System.Globalization.CultureInfo.InvariantCulture);
        response.Headers["X-Page"] = index.ToString(System.Globalization.CultureInfo.InvariantCulture);
        response.Headers["X-Page-Size"] = size.ToString(System.Globalization.CultureInfo.InvariantCulture);

        var builder = new StringBuilder();
        builder.Append("<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n");
        builder.Append("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">\r\n");
        foreach (var entry in products)
            builder.Append("  <url><loc>").Append(Escape(baseUrl + "/products/" + entry.Id)).Append("</loc></url>\r\n");
        foreach (var entry in categories)
            AppendCategory(builder, baseUrl, entry);
        builder.Append("</urlset>\r\n");

        return Results.Text(builder.ToString(), "application/xml; charset=utf-8", Encoding.UTF8);
    }

    private static void AppendCategory(StringBuilder builder, string baseUrl, SitemapEntry entry)
    {
        var path = string.IsNullOrEmpty(entry.Slug)
            ? $"/categories/?id={entry.Id}"
            : $"/categories/{Uri.EscapeDataString(entry.Slug)}";
        builder.Append("  <url><loc>").Append(Escape(baseUrl + path)).Append("</loc></url>\r\n");
    }

    private static string Escape(string value) =>
        value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

    private sealed record SitemapEntry(string Id, string Slug);
}
