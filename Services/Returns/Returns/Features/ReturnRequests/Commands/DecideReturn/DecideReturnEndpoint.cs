using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Returns.Domain.ReturnRequests;
using OnlineShop.Services.Returns.Persistence;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Returns.Features.ReturnRequests.Commands.DecideReturn;

/// <summary>
/// The three back-office decisions. Each one loads the aggregate, asks the state machine, and saves;
/// an illegal jump comes back as <c>return.invalid_transition</c> (409) instead of being persisted.
/// </summary>
internal static class DecideReturnEndpoint
{
    internal static IEndpointRouteBuilder MapDecideReturnEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("/api/admin/returns").RequireAuthorization("BackOffice");
        admin.MapPost("/{id:guid}/approve", (Guid id, ApproveReturnRequest? body, IReturnsDbContext db, CancellationToken ct) =>
            HandleAsync(id, db, request => request.Approve(body?.Note), ct));
        admin.MapPost("/{id:guid}/reject", (Guid id, RejectReturnRequest body, IReturnsDbContext db, CancellationToken ct) =>
            HandleAsync(id, db, request => request.Reject(body.Note), ct));
        admin.MapPost("/{id:guid}/inspect", (Guid id, InspectReturnRequest? body, IReturnsDbContext db, CancellationToken ct) =>
            HandleAsync(id, db, request => request.Inspect(body?.Note, body?.ApprovedLinesAmount), ct));
        admin.MapPost("/{id:guid}/cancel", (Guid id, IReturnsDbContext db, CancellationToken ct) =>
            HandleAsync(id, db, request => request.Cancel(), ct));
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(Guid id, IReturnsDbContext db, Action<ReturnRequest> decide,
        CancellationToken cancellationToken)
    {
        // Tracked read: Query<T>() is AsNoTracking, so a decision made on it would never be saved.
        var request = await db.Set<ReturnRequest>()
            .Include(candidate => candidate.Lines)
            .FirstOrDefaultAsync(candidate => candidate.Id == new Domain.ReturnRequests.StronglyTypeds.ReturnRequestId(id),
                cancellationToken);
        if (request is null) throw DomainException.NotFound(ErrorCodes.ReturnLineInvalid, "درخواست مرجوعی پیدا نشد.");

        decide(request);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(request.ToResponse(DateTimeOffset.UtcNow));
    }
}
