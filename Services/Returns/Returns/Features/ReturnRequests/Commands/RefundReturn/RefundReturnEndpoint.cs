using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Returns.Domain.ReturnRequests;
using OnlineShop.Services.Returns.Domain.ReturnRequests.Enumerations;
using OnlineShop.Services.Returns.Persistence;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Returns.Features.ReturnRequests.Commands.RefundReturn;

/// <summary>
/// Starts or replays the one Payments refund linked to this return, then finalizes Returns only from
/// a fresh read of the persisted Payments outcome.
/// </summary>
internal static class RefundReturnEndpoint
{
    internal static IEndpointRouteBuilder MapRefundReturnEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/admin/returns/{id:guid}/refund",
                (Guid id, RefundReturnRequest? body, HttpRequest http, IReturnsDbContext db,
                    IReturnRefunds paymentRefunds, CancellationToken ct) =>
                    HandleAsync(id, body, http, db, paymentRefunds, ct))
            .RequireAuthorization("BackOffice");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(Guid id, RefundReturnRequest? body, HttpRequest http,
        IReturnsDbContext db, IReturnRefunds paymentRefunds, CancellationToken cancellationToken)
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

        var requestedDestination = request.Destination switch
        {
            RefundDestination.Wallet => "Wallet",
            RefundDestination.OriginalGateway => "OriginalGateway",
            _ => string.Empty
        };
        if (string.IsNullOrEmpty(requestedDestination) || request.TotalRefund <= 0)
            return FinancialConfirmationRequired();

        var requestResult = await paymentRefunds.RequestAsync(new ReturnRefundRequest(
            request.Id.Value,
            request.OrderId,
            request.CustomerId,
            request.TotalRefund,
            request.CurrencyCode,
            requestedDestination,
            idempotencyKey), cancellationToken);
        if (requestResult.ErrorCode is not null)
            return requestResult.ErrorCode == ErrorCodes.IdempotencyKeyReused
                ? IntentConflict()
                : FinancialConfirmationRequired();

        // The command result is not itself proof. Finalization consumes only a persisted, read-only
        // Payments row linked to this exact ReturnRequestId and matching all approved facts.
        var evidence = await paymentRefunds.FindAsync(request.Id.Value, cancellationToken);
        if (evidence is null || evidence.Status != "Succeeded"
            || evidence.ReturnRequestId != request.Id.Value
            || evidence.OrderId != request.OrderId
            || evidence.RecipientId != request.CustomerId
            || evidence.Amount != request.TotalRefund
            || !string.Equals(evidence.Currency, request.CurrencyCode, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(evidence.RequestedDestination, requestedDestination, StringComparison.Ordinal)
            || !string.Equals(evidence.ActualDestination, requestedDestination, StringComparison.Ordinal)
            || evidence.CompletedAt is null)
            return FinancialConfirmationRequired();

        request.MarkRefunded($"payments-refund:{evidence.RefundId:N}");
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(request.ToResponse(DateTimeOffset.UtcNow));
    }

    private static IResult FinancialConfirmationRequired() => Results.Problem(
        title: "بازپرداخت نهایی نشد",
        detail: "نهایی‌کردن مرجوعی تا تأیید نتیجهٔ مالی در دسترس نیست.",
        statusCode: StatusCodes.Status409Conflict,
        extensions: new Dictionary<string, object?>
        {
            ["code"] = ErrorCodes.ReturnFinancialConfirmationRequired
        });

    private static IResult IntentConflict() => Results.Problem(
        title: "مشخصات درخواست بازپرداخت با ثبت قبلی سازگار نیست",
        detail: "برای این مرجوعی یک تعهد بازپرداخت با مشخصات متفاوت ثبت شده است.",
        statusCode: StatusCodes.Status409Conflict,
        extensions: new Dictionary<string, object?>
        {
            ["code"] = ErrorCodes.IdempotencyKeyReused
        });
}
