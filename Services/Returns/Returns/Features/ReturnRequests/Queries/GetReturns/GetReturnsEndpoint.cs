using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Returns.Domain.ReturnRequests;
using OnlineShop.Services.Returns.Persistence;
using System.Security.Claims;

namespace OnlineShop.Services.Returns.Features.ReturnRequests.Queries.GetReturns;

/// <summary>
/// Two reads with one shape: a customer sees only their own returns, back office sees the queue.
/// Both filter in SQL and page, so no unbounded query reaches the database.
/// </summary>
internal static class GetReturnsEndpoint
{
    internal static IEndpointRouteBuilder MapGetReturnsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // Paging parameters carry defaults: without them the minimal API treats the query string as
        // required and answers 500 instead of the first page.
        endpoints.MapGet("/api/returns", (HttpContext http, IReturnsDbContext db, CancellationToken ct,
                int page = 1, int pageSize = 20) => HandleMineAsync(http, db, page, pageSize, ct))
            .RequireAuthorization("Customer");
        endpoints.MapGet("/api/returns/{id:guid}", HandleOneAsync).RequireAuthorization("Customer");

        var admin = endpoints.MapGroup("/api/admin/returns").RequireAuthorization("BackOffice");
        admin.MapGet("", (IReturnsDbContext db, string? status, int page = 1, int pageSize = 20, CancellationToken ct = default) =>
            HandleQueueAsync(db, status, page, pageSize, ct));
        admin.MapGet("/{id:guid}", HandleAdminOneAsync);
        return endpoints;
    }

    private static async Task<IResult> HandleMineAsync(HttpContext http, IReturnsDbContext db, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(http.User.FindFirstValue(ClaimTypes.NameIdentifier), out var customerId))
            return Results.Forbid();
        return await PageAsync(db, request => request.CustomerId == customerId, null, page, pageSize, cancellationToken);
    }

    private static async Task<IResult> HandleOneAsync(Guid id, HttpContext http, IReturnsDbContext db,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(http.User.FindFirstValue(ClaimTypes.NameIdentifier), out var customerId))
            return Results.Forbid();
        var request = await db.Query<ReturnRequest>()
            .Include(candidate => candidate.Lines)
            .FirstOrDefaultAsync(candidate => candidate.Id == new Domain.ReturnRequests.StronglyTypeds.ReturnRequestId(id)
                                              && candidate.CustomerId == customerId, cancellationToken);
        return request is null ? Results.NotFound() : Results.Ok(request.ToResponse(DateTimeOffset.UtcNow));
    }

    private static async Task<IResult> HandleQueueAsync(IReturnsDbContext db, string? status, int page, int pageSize,
        CancellationToken cancellationToken) =>
        await PageAsync(db, null, status, page, pageSize, cancellationToken);

    private static async Task<IResult> HandleAdminOneAsync(Guid id, IReturnsDbContext db, CancellationToken cancellationToken)
    {
        var request = await db.Query<ReturnRequest>()
            .Include(candidate => candidate.Lines)
            .FirstOrDefaultAsync(candidate => candidate.Id == new Domain.ReturnRequests.StronglyTypeds.ReturnRequestId(id),
                cancellationToken);
        return request is null ? Results.NotFound() : Results.Ok(request.ToResponse(DateTimeOffset.UtcNow));
    }

    private static async Task<IResult> PageAsync(IReturnsDbContext db,
        System.Linq.Expressions.Expression<Func<ReturnRequest, bool>>? filter, string? status, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize == 0 ? 20 : pageSize, 1, 100);

        // The response carries the returned lines, so they load with the page in one query.
        IQueryable<ReturnRequest> query = db.Query<ReturnRequest>().Include(request => request.Lines);
        if (filter is not null) query = query.Where(filter);
        if (Enum.TryParse<Domain.ReturnRequests.Enumerations.ReturnStatus>(status, true, out var parsed))
            query = query.Where(request => request.Status == parsed);

        var totalCount = await query.CountAsync(cancellationToken);
        var rows = await query.OrderByDescending(request => request.RequestedAt).ThenByDescending(request => request.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        return Results.Ok(new ReturnPage(rows.Select(request => request.ToResponse(now)).ToArray(), page, pageSize, totalCount));
    }
}
