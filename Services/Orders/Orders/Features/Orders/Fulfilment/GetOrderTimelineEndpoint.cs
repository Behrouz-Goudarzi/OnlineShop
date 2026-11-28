using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;

namespace OnlineShop.Services.Orders.Features.Orders.Fulfilment;

internal sealed record OrderTimelineRow(Guid Id, string Kind, string? FromStatus, string? ToStatus, string Actor,
    string? Note, DateTimeOffset OccurredAt);

internal sealed record OrderTimelineResponse(Guid OrderId, IReadOnlyList<OrderTimelineRow> Entries);

/// <summary>
/// §6 timeline. The customer tracking page and the back-office order detail read the same list; the
/// lookup filters by owner unless the caller is back office, so an order id alone is not enough (IDOR).
/// </summary>
internal static class GetOrderTimelineEndpoint
{
    internal static IEndpointRouteBuilder MapGetOrderTimelineEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/orders/{orderId:guid}/timeline", HandleAsync)
            .WithName("GetOrderTimeline")
            .RequireAuthorization("CustomerOrBackOffice");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(Guid orderId, IOrdersDbContext db, ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var isBackOffice = principal.IsInRole("BackOffice") || principal.IsInRole("Admin");
        Guid? customerId = Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var parsed)
            ? parsed
            : null;

        var head = await db.Query<Order>()
            .Where(order => order.Id == OrderId.From(orderId))
            .Select(order => new { order.CustomerId })
            .FirstOrDefaultAsync(cancellationToken);
        if (head is null) return Results.NotFound();
        if (!isBackOffice && (customerId is null || head.CustomerId != customerId)) return Results.Forbid();

        var rows = await db.Query<Order>()
            .Where(order => order.Id == OrderId.From(orderId))
            .SelectMany(order => order.Timeline)
            .OrderBy(entry => entry.OccurredAt)
            .Select(entry => new OrderTimelineRow(entry.Id.Value, entry.Kind.ToString(),
                entry.FromStatus == null ? null : entry.FromStatus.ToString(),
                entry.ToStatus == null ? null : entry.ToStatus.ToString(),
                entry.Actor, entry.Note, entry.OccurredAt))
            .ToListAsync(cancellationToken);

        return Results.Ok(new OrderTimelineResponse(orderId, rows));
    }
}
