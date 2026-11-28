using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Orders.Features.Orders.Fulfilment;

internal sealed record ShipLineRequest(Guid OrderLineId, decimal Quantity);
internal sealed record ShipOrderRequest(IReadOnlyList<ShipLineRequest> Lines, string? Carrier, string? TrackingNumber);
internal sealed record ShipOrderResponse(Guid Id, string Status, string StatusTitle, bool PartiallyShipped,
    decimal ShippedLines, decimal OutstandingLines);

/// <summary>
/// §6 partial shipment: hands the given quantities to the courier. The order status follows the
/// lines, so a partly shipped order is <c>PartiallyShipped</c> and the rest stays in the queue.
/// </summary>
internal static class ShipOrderEndpoint
{
    internal static IEndpointRouteBuilder MapShipOrderEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/orders/{orderId:guid}/ship", HandleAsync)
            .WithName("ShipOrder")
            // The warehouse keeper is the person who actually hands the parcel to the courier.
            .RequireAuthorization("Warehouse");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(Guid orderId, ShipOrderRequest request, IOrdersDbContext db,
        ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        if (request.Lines is null || request.Lines.Count == 0)
            return Results.Problem("حداقل یک قلم برای ارسال انتخاب کنید.", statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?> { ["code"] = ErrorCodes.OrderShipmentQuantityInvalid });

        var order = await db.Set<Order>().Include(x => x.Lines).Include(x => x.Timeline)
            .FirstOrDefaultAsync(x => x.Id == OrderId.From(orderId), cancellationToken);
        if (order is null) return Results.NotFound();

        var actor = FulfilmentActor.Resolve(principal);
        foreach (var line in request.Lines)
            order.ShipLine(line.OrderLineId, line.Quantity, actor, request.Carrier, request.TrackingNumber);

        await db.SaveChangesAsync(cancellationToken);

        var shipped = order.Lines.Sum(x => x.ShippedQuantity);
        var outstanding = order.Lines.Sum(x => x.OutstandingQuantity);
        return Results.Ok(new ShipOrderResponse(order.Id.Value, order.Status.ToString(),
            OrderStatusMachine.Label(order.Status), order.IsPartiallyShipped, shipped, outstanding));
    }
}
