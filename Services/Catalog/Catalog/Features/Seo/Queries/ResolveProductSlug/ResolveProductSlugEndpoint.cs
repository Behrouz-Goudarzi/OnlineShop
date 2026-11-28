using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.Entities;
using OnlineShop.Services.Catalog.Domain.Products.Enumerations;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Shared.Seedwork.Text;

namespace OnlineShop.Services.Catalog.Features.Seo.Queries.ResolveProductSlug;

internal sealed record ResolvedProduct(Guid ProductId, string Name, string Slug);
internal sealed record SimilarProduct(Guid ProductId, string Name, string Slug);

/// <summary>
/// §10: the readable product address. The answer is the status a crawler needs:
/// <list type="bullet">
/// <item>200 with the product when the slug is current or was retired by a rename (the client then
/// keeps one canonical link),</item>
/// <item>410 when the slug belonged to a product that is no longer sold, with a few suggestions so
/// the visitor is not dropped on a dead end,</item>
/// <item>404 when no product ever answered to it.</item>
/// </list>
/// </summary>
internal static class ResolveProductSlugEndpoint
{
    private const int MaxSuggestions = 5;

    internal static IEndpointRouteBuilder MapResolveProductSlugEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/catalog/products/by-slug/{slug}", HandleAsync)
            .WithName("ResolveProductSlug").AllowAnonymous();
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(string slug, ICatalogDbContext db, IOptions<SeoOptions> options,
        CancellationToken cancellationToken)
    {
        var wanted = PersianText.Slugify(Uri.UnescapeDataString(slug));
        if (string.IsNullOrEmpty(wanted)) return Results.NotFound();

        // If two products ever shared an address, a live one must win over an archived one.
        var product = await db.Query<Product>().AsNoTracking()
            .Where(item => item.Slug == wanted)
            .OrderBy(item => item.Status == ProductStatus.Published ? 0 : 1)
            .FirstOrDefaultAsync(cancellationToken);
        if (product is not null)
        {
            if (product.Status == ProductStatus.Published)
                return Results.Ok(new { status = "ok", product = new ResolvedProduct(product.Id.Value, product.Name, product.Slug) });
            // An archived product is gone; a draft is not public yet (404) rather than withdrawn.
            return product.Status == ProductStatus.Archived
                ? await GoneAsync(db, product, options.Value, cancellationToken)
                : Results.NotFound();
        }

        var retired = await db.Query<ProductSlugHistory>().AsNoTracking()
            .Where(entry => entry.Slug == wanted)
            .OrderByDescending(entry => entry.RetiredAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (retired is not null)
        {
            var target = await db.Query<Product>().AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == retired.ProductId, cancellationToken);
            if (target is { Status: var status } && status == ProductStatus.Published)
                return Results.Ok(new { status = "moved", product = new ResolvedProduct(target.Id.Value, target.Name, target.Slug) });
            if (target is null) return Results.NotFound();
            return target.Status == ProductStatus.Archived
                ? await GoneAsync(db, target, options.Value, cancellationToken)
                : Results.NotFound();
        }

        // Nothing has ever answered to that address. Offer the closest names so the visitor can
        // still find what they came for, and answer 404 because the address was never a product.
        var suggestions = await SuggestAsync(db, wanted, options.Value, cancellationToken);
        return Results.NotFound(new { status = "unknown", suggestions });
    }

    private static async Task<IResult> GoneAsync(ICatalogDbContext db, Product product, SeoOptions options,
        CancellationToken cancellationToken)
    {
        var suggestions = await SuggestAsync(db, product.Slug, options, cancellationToken);
        return Results.Json(new
        {
            status = "gone",
            message = "این کالا دیگر در فروشگاه عرضه نمی‌شود.",
            suggestions
        }, statusCode: StatusCodes.Status410Gone);
    }

    /// <summary>
    /// Similar products by the longest token of the requested address. The catalogue is searched with
    /// the Persian normalization, so «آلو-بخارا» and «آلو بخارا» find the same rows.
    /// </summary>
    private static async Task<IReadOnlyList<SimilarProduct>> SuggestAsync(ICatalogDbContext db, string slug,
        SeoOptions options, CancellationToken cancellationToken)
    {
        var token = slug.Split('-', StringSplitOptions.RemoveEmptyEntries)
            .Where(part => part.Length >= Math.Max(1, options.MinimumSearchTokenLength))
            .OrderByDescending(part => part.Length)
            .FirstOrDefault();
        if (token is null) return [];

        return await db.Query<Product>().AsNoTracking()
                .Where(item => item.Status == ProductStatus.Published && item.Name.Contains(token))
                .OrderBy(item => item.Name)
                .Take(MaxSuggestions)
                .Select(item => new SimilarProduct(item.Id.Value, item.Name, item.Slug))
                .ToListAsync(cancellationToken);
    }
}
