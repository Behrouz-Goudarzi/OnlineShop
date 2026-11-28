using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;

namespace OnlineShop.Services.Orders.Features.Orders.Fulfilment;

internal sealed record DeliveryFailedRequest(string Reason, string? Note);
internal sealed record DeliveryFailedResponse(Guid Id, string Status, string StatusTitle, string Reason);

/// <summary>
/// §6: courier failure, lost parcel, failed attempt, wrong address, a refused cash-on-delivery parcel
/// or damage in transit. The order moves to <c>DeliveryFailed</c>; from there it can be re-shipped or
/// closed (refund) through the normal status endpoint.
/// </summary>
internal static class ReportDeliveryFailureEndpoint
{
    internal static IEndpointRouteBuilder MapReportDeliveryFailureEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/orders/{orderId:guid}/delivery-failed", HandleAsync)
            .WithName("ReportDeliveryFailure")
            .RequireAuthorization("BackOffice");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(Guid orderId, DeliveryFailedRequest request, IOrdersDbContext db,
        ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<DeliveryFailureReason>(request.Reason, true, out var reason))
            return Results.Problem("علت تحویل ناموفق شناخته نشد.", statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?> { ["code"] = Shared.Seedwork.Errors.ErrorCodes.RequestInvalid });

        var order = await db.Set<Order>().Include(x => x.Timeline)
            .FirstOrDefaultAsync(x => x.Id == OrderId.From(orderId), cancellationToken);
        if (order is null) return Results.NotFound();

        order.RecordDeliveryFailure(reason, FulfilmentActor.Resolve(principal), request.Note);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new DeliveryFailedResponse(order.Id.Value, order.Status.ToString(),
            OrderStatusMachine.Label(order.Status), reason.ToString()));
    }
}
