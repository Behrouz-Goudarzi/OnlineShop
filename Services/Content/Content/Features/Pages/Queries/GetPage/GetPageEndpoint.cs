using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Content.Domain;

namespace OnlineShop.Services.Content.Features.Pages.Queries.GetPage;

internal static class GetPageEndpoint
{
    internal static IEndpointRouteBuilder MapGetPageEndpoint(this IEndpointRouteBuilder endpoints) { endpoints.MapGet("/api/content/pages/{slug}", async (string slug, IContentDbContext db, CancellationToken ct) => await db.Query<ContentPage>().Where(x => x.Slug.Value == slug.Trim('/').ToLower() && x.Status == PublicationStatus.Published).Select(PageResponse.Selector).SingleOrDefaultAsync(ct) is { } page ? Results.Ok(page) : Results.NotFound()).AllowAnonymous(); return endpoints; }
}
