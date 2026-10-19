using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Content.Domain;

namespace OnlineShop.Services.Content.Features.Pages.Queries.GetPlacement;

internal static class GetPlacementEndpoint
{
    internal static IEndpointRouteBuilder MapGetPlacementEndpoint(this IEndpointRouteBuilder endpoints) { endpoints.MapGet("/api/content/placements/{placement}", async (PagePlacement placement, Guid? productId, int? page, int? pageSize, IContentDbContext db, CancellationToken ct) => { var size = Math.Clamp(pageSize ?? 20, 1, 100); var number = Math.Max(page ?? 1, 1); var query = db.Query<ContentPage>().Where(x => x.Placement == placement && x.Status == PublicationStatus.Published && (x.ProductId == null || x.ProductId == productId)); var total = await query.CountAsync(ct); var items = await query.OrderBy(x => x.SortOrder).ThenByDescending(x => x.PublishedAt).Skip((number - 1) * size).Take(size).Select(PageResponse.Selector).ToListAsync(ct); return Results.Ok(new PagedPages(items, total, number, size)); }).AllowAnonymous(); return endpoints; }
}
