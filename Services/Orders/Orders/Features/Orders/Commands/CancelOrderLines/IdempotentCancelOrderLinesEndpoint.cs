using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Orders.Features.Orders.Fulfilment;

namespace OnlineShop.Services.Orders.Features.Orders.Commands.CancelOrderLines;

internal sealed record IdempotentCancelLineRequest(Guid OrderLineId, decimal Quantity);
internal sealed record IdempotentCancelOrderLinesRequest(
    IReadOnlyList<IdempotentCancelLineRequest>? Lines, string? Reason);
internal sealed record IdempotentCancelOrderLinesResponse(
    string Code, Guid? OperationId, bool CancellationApplied, bool RestockConfirmed,
    string? Status, string? StatusTitle, decimal CanceledAmount, decimal TotalCanceledAmount,
    int RestockedLines, string? RetryInstruction = null);

internal static class IdempotentCancelOrderLinesEndpoint
{
    internal static IEndpointRouteBuilder MapIdempotentCancelOrderLinesEndpoint(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/v2/orders/{orderId:guid}/cancel-lines", HandleAsync)
            .WithName("CancelOrderLinesIdempotently")
            .RequireAuthorization("BackOffice");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(Guid orderId, IdempotentCancelOrderLinesRequest? request,
        HttpContext context, CancelOrderLinesCommandHandler commandHandler,
        DeliverOrderCancellationRestockHandler deliveryHandler, ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var keys = context.Request.Headers["Idempotency-Key"];
        if (keys.Count != 1 || !Guid.TryParse(keys[0], out var requestKey) || requestKey == Guid.Empty)
            return Results.Json(new { code = "invalid_idempotency_key" }, statusCode: StatusCodes.Status400BadRequest);

        if (request is null || request.Lines is null || request.Lines.Count == 0)
            return Results.Json(new { code = "invalid_cancellation_request" }, statusCode: StatusCodes.Status400BadRequest);

        var initiatedByUserIdClaim = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(initiatedByUserIdClaim, out var initiatedByUserId) || initiatedByUserId == Guid.Empty)
            return Results.Unauthorized();

        CancelOrderLinesCommandResult command;
        try
        {
            command = await commandHandler.HandleAsync(new CancelOrderLinesCommand(orderId, requestKey,
                request.Lines.Select(line => new CancelOrderLineCommand(line.OrderLineId, line.Quantity)).ToArray(),
                request.Reason, FulfilmentActor.Resolve(principal), initiatedByUserId), cancellationToken);
        }
        catch (ArgumentException)
        {
            return Results.Json(new { code = "invalid_cancellation_request" },
                statusCode: StatusCodes.Status400BadRequest);
        }

        if (command.Status == CancelOrderLinesCommandStatus.OrderNotFound)
            return Results.NotFound();
        if (command.Status == CancelOrderLinesCommandStatus.Conflict)
            return Results.Json(new IdempotentCancelOrderLinesResponse("idempotency_conflict", null,
                false, false, null, null, 0, 0, 0), statusCode: StatusCodes.Status409Conflict);

        var operationId = command.OperationId!.Value;
        OrderCancellationRestockDeliveryResult delivery;
        try
        {
            delivery = await deliveryHandler.HandleAsync(operationId, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return Pending(command, operationId);
        }

        return delivery.Status switch
        {
            OrderCancellationRestockDeliveryStatus.Confirmed or
                OrderCancellationRestockDeliveryStatus.AlreadyConfirmed => Results.Json(
                    new IdempotentCancelOrderLinesResponse("confirmed", operationId, true, true,
                        command.OrderStatus?.ToString(), command.OrderStatusTitle, command.CanceledAmount,
                        command.TotalCanceledAmount, command.RestockedLines),
                    statusCode: StatusCodes.Status200OK),
            OrderCancellationRestockDeliveryStatus.Blocked => Results.Json(
                new IdempotentCancelOrderLinesResponse("restock_blocked", operationId, true, false,
                    command.OrderStatus?.ToString(), command.OrderStatusTitle, command.CanceledAmount,
                    command.TotalCanceledAmount, command.RestockedLines),
                statusCode: StatusCodes.Status409Conflict),
            _ => Pending(command, operationId)
        };
    }

    private static IResult Pending(CancelOrderLinesCommandResult command, Guid operationId) => Results.Json(
        new IdempotentCancelOrderLinesResponse("restock_pending", operationId, true, false,
            command.OrderStatus?.ToString(), command.OrderStatusTitle, command.CanceledAmount,
            command.TotalCanceledAmount, command.RestockedLines,
            "Retry the same request with the same Idempotency-Key and body."),
        statusCode: StatusCodes.Status202Accepted);
}
