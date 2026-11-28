using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.Entities;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Shared.Seedwork.Errors;
using OnlineShop.Shared.Seedwork.Text;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.SetProductSeo;

internal sealed record SetProductSeoRequest(string? Sku, string? Brand, string? SeoTitle, string? SeoDescription,
    string? CanonicalUrl, string? Slug);

/// <summary>
/// §10: the back-office form for the catalogue facts a shopper never sees but a search engine does.
/// The SKU and the slug are unique across the catalogue: the check happens here, on write, so the
/// database can hold a plain index and a duplicate answers a clear 409 instead of a 500.
/// </summary>
internal static class SetProductSeoEndpoint
{
    internal static IEndpointRouteBuilder MapSetProductSeoEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("/api/catalog/products/{productId:guid}/seo", HandleAsync)
            .WithName("SetCatalogProductSeo");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(Guid productId, SetProductSeoRequest request,
        ICatalogDbContext db, CancellationToken cancellationToken)
    {
        var id = new ProductId(productId);
        // Tracked on purpose: this command changes the aggregate, and the read-side Query<T>() is
        // AsNoTracking, so saving through it would silently write nothing.
        var product = await db.Set<Product>().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (product is null) return Results.NotFound();

        var sku = Normalize(request.Sku);
        if (sku is not null)
        {
            var taken = await db.Query<Product>().AsNoTracking()
                .AnyAsync(item => item.Sku == sku && item.Id != id, cancellationToken);
            if (taken) return Conflict(ErrorCodes.CatalogSkuConflict, "این کد کالا قبلاً ثبت شده است.");
        }

        var slug = string.IsNullOrWhiteSpace(request.Slug) ? null : PersianText.Slugify(request.Slug);
        if (slug is not null && !string.Equals(slug, product.Slug, StringComparison.Ordinal))
        {
            var takenByProduct = await db.Query<Product>().AsNoTracking()
                .AnyAsync(item => item.Slug == slug && item.Id != id, cancellationToken);
            var takenByHistory = await db.Query<ProductSlugHistory>().AsNoTracking()
                .AnyAsync(entry => entry.Slug == slug && entry.ProductId != id, cancellationToken);
            if (takenByProduct || takenByHistory)
                return Conflict(ErrorCodes.CatalogSlugConflict, "این نشانی قبلاً برای کالای دیگری استفاده شده است.");
            product.RenameSlug(slug, DateTimeOffset.UtcNow);
        }

        // The SKU is stored in the normalized shape that the uniqueness check compares, so two
        // spellings of the same code cannot both exist.
        product.SetMerchandising(sku, request.Brand, request.SeoTitle, request.SeoDescription,
            request.CanonicalUrl);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new
        {
            product.Id,
            Sku = product.Sku,
            Brand = product.Brand,
            SeoTitle = product.SeoTitle,
            SeoDescription = product.SeoDescription,
            CanonicalUrl = product.CanonicalUrl,
            Slug = product.Slug
        });
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value)
        ? null
        : PersianText.Normalize(value).Trim().ToUpperInvariant();

    private static IResult Conflict(string code, string message) =>
        Results.Problem(message, statusCode: StatusCodes.Status409Conflict,
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
