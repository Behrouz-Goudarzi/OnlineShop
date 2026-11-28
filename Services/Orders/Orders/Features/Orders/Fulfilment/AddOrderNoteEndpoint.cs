using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;

namespace OnlineShop.Services.Orders.Features.Orders.Fulfilment;

internal sealed record AddOrderNoteRequest(string Text);
internal sealed record OrderNoteResponse(Guid Id, string Text, string Author, DateTimeOffset CreatedAt);

/// <summary>§6: an admin note. Notes are append-only and also appear in the timeline.</summary>
internal static class AddOrderNoteEndpoint
{
    internal static IEndpointRouteBuilder MapAddOrderNoteEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/orders/{orderId:guid}/notes", HandleAsync)
            .WithName("AddOrderNote")
            .RequireAuthorization("BackOffice");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(Guid orderId, AddOrderNoteRequest request, IOrdersDbContext db,
        ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        var order = await db.Set<Order>().Include(x => x.Timeline)
            .FirstOrDefaultAsync(x => x.Id == OrderId.From(orderId), cancellationToken);
        if (order is null) return Results.NotFound();

        var note = order.AddNote(request.Text, FulfilmentActor.Resolve(principal));
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new OrderNoteResponse(note.Id.Value, note.Text, note.Author, note.CreatedAt));
    }
}
