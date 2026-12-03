using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Orders.Features.Orders.Fulfilment;

internal sealed record CancelLineRequest(Guid OrderLineId, decimal Quantity);
internal sealed record CancelOrderLinesRequest(IReadOnlyList<CancelLineRequest> Lines, string? Reason);
internal sealed record CancelOrderLinesResponse(Guid Id, string Status, string StatusTitle, decimal CanceledAmount,
    decimal TotalCanceledAmount, int RestockedLines);

/// <summary>
/// §6 partial cancel after payment and before shipping. Cancelled goods go back to stock through the
/// inventory ledger, and the money they represent is reported so the caller can refund it through
/// <c>POST /api/payments/refunds</c> (which is the only place money leaves the shop).
/// </summary>
internal static class CancelOrderLinesEndpoint
{
    internal static IEndpointRouteBuilder MapCancelOrderLinesEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/orders/{orderId:guid}/cancel-lines", HandleAsync)
            .WithName("CancelOrderLines")
            .RequireAuthorization("BackOffice");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(Guid orderId, CancelOrderLinesRequest request, IOrdersDbContext db,
        IRestockService restock, ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        if (request.Lines is null || request.Lines.Count == 0)
            return Results.Problem("حداقل یک قلم برای لغو انتخاب کنید.", statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?> { ["code"] = ErrorCodes.OrderCancelPartialNotAllowed });

        var order = await db.Set<Order>().Include(x => x.Lines).Include(x => x.Timeline)
            .FirstOrDefaultAsync(x => x.Id == OrderId.From(orderId), cancellationToken);
        if (order is null) return Results.NotFound();

        var actor = FulfilmentActor.Resolve(principal);
        var before = order.CanceledLinesAmount;
        var canceledQuantitiesBefore = order.Lines.ToDictionary(line => line.Id.Value, line => line.CanceledQuantity);
        foreach (var line in request.Lines)
            order.CancelLine(line.OrderLineId, line.Quantity, actor, request.Reason);

        await db.SaveChangesAsync(cancellationToken);

        // The goods never left the warehouse, so they go straight back into stock as ledger movements.
        var restockLines = BuildRestockLines(order, canceledQuantitiesBefore);
        var restocked = restockLines.Length == 0
            ? 0
            : await restock.RestockAsync(CancellationKey(order), restockLines, "order-partial-cancel", cancellationToken);

        return Results.Ok(new CancelOrderLinesResponse(order.Id.Value, order.Status.ToString(),
            OrderStatusMachine.Label(order.Status), order.CanceledLinesAmount - before, order.CanceledLinesAmount, restocked));
    }

    internal static RestockLine[] BuildRestockLines(Order order, IReadOnlyDictionary<Guid, decimal> canceledQuantitiesBefore) =>
        order.Lines
            .Select(line => new RestockLine(line.ProductId.Value,
                line.CanceledQuantity - canceledQuantitiesBefore.GetValueOrDefault(line.Id.Value)))
            .Where(line => line.Quantity > 0)
            .ToArray();

    /// <summary>
    /// A stable key per cancellation event: the same retried request maps to the same ledger
    /// reference and writes nothing, while a genuinely new cancellation of the same product maps to
    /// a different one. The cumulative cancelled quantity is what makes the two cases distinct.
    /// </summary>
    private static Guid CancellationKey(Order order)
    {
        var signature = string.Join('|', order.Lines
            .OrderBy(line => line.Id.Value)
            .Select(line => $"{line.Id.Value:N}:{line.CanceledQuantity}"));
        var hash = MD5.HashData(Encoding.UTF8.GetBytes($"{order.Id.Value:N}|{signature}"));
        return new Guid(hash);
    }
}
