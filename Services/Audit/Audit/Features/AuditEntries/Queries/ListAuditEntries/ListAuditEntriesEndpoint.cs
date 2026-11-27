using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Audit.Persistence;

namespace OnlineShop.Services.Audit.Features.AuditEntries.Queries.ListAuditEntries;

internal static class ListAuditEntriesEndpoint
{
    internal static IEndpointRouteBuilder MapListAuditEntriesEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/admin/audit", async (
            IAuditDbContext db,
            CancellationToken ct,
            int page = 1,
            int pageSize = 50,
            string? entityType = null,
            string? actorId = null,
            DateTimeOffset? from = null,
            DateTimeOffset? to = null) =>
        {
            var result = await ListAuditEntriesHandler.HandleAsync(
                db, new ListAuditEntriesQuery(page, pageSize, entityType, actorId, from, to), ct);
            return Results.Ok(result);
        })
        .WithName("ListAuditEntries")
        .WithSummary("Lists recorded administrative actions, newest first.");

        return endpoints;
    }
}
