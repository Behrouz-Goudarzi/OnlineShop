using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Content.Domain;

namespace OnlineShop.Services.Content.Features.Pages.Queries.GetArticles;

internal static class GetArticlesEndpoint
{
    internal static IEndpointRouteBuilder MapGetArticlesEndpoint(this IEndpointRouteBuilder endpoints) { endpoints.MapGet("/api/content/articles", async (ContentKind? kind, int? page, int? pageSize, IContentDbContext db, CancellationToken ct) => { var number = Math.Max(page ?? 1, 1); var size = Math.Clamp(pageSize ?? 20, 1, 50); var query = db.Query<ContentPage>().Where(x => x.Status == PublicationStatus.Published && x.Kind != ContentKind.Page && (kind == null || x.Kind == kind)); var total = await query.CountAsync(ct); var items = await query.OrderByDescending(x => x.PublishedAt).Skip((number - 1) * size).Take(size).Select(PageResponse.Selector).ToListAsync(ct); return Results.Ok(new PagedPages(items, total, number, size)); }).AllowAnonymous(); return endpoints; }
}
