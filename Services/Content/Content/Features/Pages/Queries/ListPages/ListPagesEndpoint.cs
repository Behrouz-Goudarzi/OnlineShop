using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Content.Domain;

namespace OnlineShop.Services.Content.Features.Pages.Queries.ListPages;

internal static class ListPagesEndpoint
{
    internal static IEndpointRouteBuilder MapListPagesEndpoint(this IEndpointRouteBuilder endpoints) { endpoints.MapGet("/api/admin/content/pages", async (IContentDbContext db, CancellationToken ct) => Results.Ok(await db.Query<ContentPage>().OrderByDescending(x => x.UpdatedAt).Select(PageResponse.Selector).ToListAsync(ct))).RequireAuthorization("BackOffice"); return endpoints; }
}
