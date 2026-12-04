using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Services.Orders.Features.Orders.Commands.CancelOrderLines;
using OnlineShop.Services.Orders.Persistence;

namespace OnlineShop.Services.Orders.Features.Orders.Queries.GetCancellationReceipt;

internal sealed record CancellationReceiptQueryResponse(
    Guid OperationId, bool CancellationApplied, string RestockConfirmation);

internal sealed class CancellationReceiptQueryMetadata { }

internal sealed class CancellationReceiptAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _defaultHandler = new();

    public Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (context.GetEndpoint()?.Metadata.GetMetadata<CancellationReceiptQueryMetadata>() is not null)
            context.Response.Headers.CacheControl = "no-store";

        return _defaultHandler.HandleAsync(next, context, policy, authorizeResult);
    }
}

internal static class CancellationReceiptEndpoint
{
    private const string ImpersonationReadOnlyClaim = "impersonation_read_only";

    internal static IEndpointRouteBuilder MapCancellationReceiptQueryEndpoint(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/v2/orders/{orderId:guid}/cancellation-receipt", HandleAsync)
            .WithName("GetOrderCancellationReceipt")
            .WithMetadata(new CancellationReceiptQueryMetadata())
            .RequireAuthorization("BackOffice");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(Guid orderId, HttpContext context,
        OrdersDbContext db, ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        context.Response.Headers.CacheControl = "no-store";

        var operatorIdValue = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(operatorIdValue, out var operatorId) || operatorId == Guid.Empty)
            return Results.Unauthorized();

        if (string.Equals(principal.FindFirst(ImpersonationReadOnlyClaim)?.Value, "true",
                StringComparison.OrdinalIgnoreCase))
            return Results.Forbid();

        var keys = context.Request.Headers["Idempotency-Key"];
        if (keys.Count != 1 || !Guid.TryParse(keys[0], out var requestKey) || requestKey == Guid.Empty)
            return Results.BadRequest();

        var receipt = await db.Set<OrderCancellationOperation>().AsNoTracking()
            .Where(operation => operation.OrderId == new OrderId(orderId)
                && operation.RequestKey == requestKey
                && operation.InitiatedByUserId == operatorId)
            .Select(operation => new CancellationReceiptQueryResponse(operation.OperationId, true,
                operation.InventoryRestockConfirmedAt == null ? "unconfirmed" : "confirmed"))
            .SingleOrDefaultAsync(cancellationToken);

        return receipt is null ? Results.NotFound() : Results.Ok(receipt);
    }
}
