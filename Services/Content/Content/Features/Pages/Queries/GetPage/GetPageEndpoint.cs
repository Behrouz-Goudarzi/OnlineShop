using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Content.Domain;

namespace OnlineShop.Services.Content.Features.Pages.Queries.GetPage;

internal static class GetPageEndpoint
{
    internal static IEndpointRouteBuilder MapGetPageEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/content/pages/{slug}", async (string slug, IContentDbContext db, CancellationToken ct) =>
        {
            // Slug is persisted through a value converter, so the filter has to compare the
            // converted type. Reading `.Value` inside the expression cannot be translated to SQL.
            var normalized = TryNormalizeSlug(slug);
            var page = normalized is null
                ? null
                : await db.Query<ContentPage>()
                    .Where(x => x.Slug == normalized && x.Status == PublicationStatus.Published)
                    .Select(PageResponse.Selector)
                    .SingleOrDefaultAsync(ct);
            return page is null ? Results.NotFound() : Results.Ok(page);
        }).AllowAnonymous();
        return endpoints;
    }

    /** A slug that cannot be normalised is simply not a page, so the caller gets a 404 rather than a 500. */
    private static ContentSlug? TryNormalizeSlug(string slug)
    {
        try { return ContentSlug.Create(slug); }
        catch (ArgumentException) { return null; }
    }
}
