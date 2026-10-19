using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Content.Domain;

namespace OnlineShop.Services.Content.Features.Pages.Commands.ChangePageStatus;

internal static class ChangePageStatusEndpoint
{
    internal static IEndpointRouteBuilder MapChangePageStatusEndpoints(this IEndpointRouteBuilder endpoints)
    { endpoints.MapPost("/api/admin/content/pages/{id:guid}/publish", (Guid id, IContentDbContext db, CancellationToken ct) => Change(id, db, ct, x => x.Publish())).RequireAuthorization("BackOffice"); endpoints.MapPost("/api/admin/content/pages/{id:guid}/unpublish", (Guid id, IContentDbContext db, CancellationToken ct) => Change(id, db, ct, x => x.Unpublish())).RequireAuthorization("BackOffice"); endpoints.MapPost("/api/admin/content/pages/{id:guid}/archive", (Guid id, IContentDbContext db, CancellationToken ct) => Change(id, db, ct, x => x.Archive())).RequireAuthorization("BackOffice"); return endpoints; }
    private static async Task<IResult> Change(Guid id, IContentDbContext db, CancellationToken ct, Action<ContentPage> action) { var page = await db.Set<ContentPage>().SingleOrDefaultAsync(x => x.Id == new ContentPageId(id), ct); if (page is null) return Results.NotFound(); action(page); await db.SaveChangesAsync(ct); return Results.Ok(PageResponse.From(page)); }
}
