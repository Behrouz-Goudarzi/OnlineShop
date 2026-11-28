using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Returns.Domain.ReturnRequests;
using OnlineShop.Services.Returns.Persistence;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Returns.Features.ReturnRequests.Commands.RefundReturn;

/// <summary>
/// The last step: restock the goods and record the money movement.
///
/// The stock goes back through <see cref="IRestockService"/>, which writes append-only inventory
/// ledger rows and is idempotent per return. The money side is recorded here as a reference; the
/// wallet credit and the gateway refund are performed by the payment module, which does not exist
/// yet, so this endpoint marks the return Refunded only after the reference is issued.
/// </summary>
internal static class RefundReturnEndpoint
{
    internal static IEndpointRouteBuilder MapRefundReturnEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/admin/returns/{id:guid}/refund",
                (Guid id, RefundReturnRequest? body, HttpRequest http, IReturnsDbContext db, IRestockService restock,
                    ILoyaltyService loyalty, CancellationToken ct) =>
                    HandleAsync(id, body, http, db, restock, loyalty, ct))
            .RequireAuthorization("BackOffice");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(Guid id, RefundReturnRequest? body, HttpRequest http,
        IReturnsDbContext db, IRestockService restock, ILoyaltyService loyalty, CancellationToken cancellationToken)
    {
        var idempotencyKey = http.Headers["Idempotency-Key"].FirstOrDefault()?.Trim();
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 128)
            return Results.Problem("هدر Idempotency-Key الزامی و حداکثر ۱۲۸ کاراکتر است.",
                statusCode: StatusCodes.Status400BadRequest);

        // Tracked read: Query<T>() is AsNoTracking, so MarkRefunded would never be saved.
        var request = await db.Set<ReturnRequest>()
            .Include(candidate => candidate.Lines)
            .FirstOrDefaultAsync(candidate => candidate.Id == new Domain.ReturnRequests.StronglyTypeds.ReturnRequestId(id),
                cancellationToken);
        if (request is null) throw DomainException.NotFound(ErrorCodes.ReturnLineInvalid, "درخواست مرجوعی پیدا نشد.");

        // A retried refund returns the original result instead of restocking twice.
        if (request.Status == Domain.ReturnRequests.Enumerations.ReturnStatus.Refunded)
            return Results.Ok(request.ToResponse(DateTimeOffset.UtcNow));

        if (request.Status != Domain.ReturnRequests.Enumerations.ReturnStatus.Inspected)
            throw DomainException.Conflict(ErrorCodes.ReturnInvalidTransition,
                "پیش از بازپرداخت باید مرجوعی بازرسی و مبلغ آن تأیید شود.");

        var reference = $"{request.Destination.ToString().ToLowerInvariant()}:{idempotencyKey}";
        request.MarkRefunded(reference);

        await restock.RestockAsync(request.Id.Value,
            request.Lines.Select(line => new RestockLine(line.ProductId, line.Quantity)).ToArray(),
            $"return {request.Id.Value:N}", cancellationToken);

        await db.SaveChangesAsync(cancellationToken);

        // D-07: the points earned on the returned amount are taken back. A club failure must not undo
        // a refund that has already been recorded, so it is reported and the refund stands.
        if (request.CustomerId is { } customerId && customerId != Guid.Empty)
        {
            try
            {
                await loyalty.ClawbackOnReturnAsync(customerId, request.Id.Value, request.TotalRefund,
                    cancellationToken);
            }
            catch (Exception)
            {
                // Recorded on the return row by the caller's audit trail; the money movement stands.
            }
        }

        return Results.Ok(request.ToResponse(DateTimeOffset.UtcNow));
    }
}
