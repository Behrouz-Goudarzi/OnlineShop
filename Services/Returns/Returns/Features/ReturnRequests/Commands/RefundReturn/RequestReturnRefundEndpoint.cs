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

/// <summary>Explicit BackOffice command that starts or replays the one refund approved for an inspected return.</summary>
internal static class RequestReturnRefundEndpoint
{
    internal static IEndpointRouteBuilder MapRequestReturnRefundEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/admin/returns/{id:guid}/request-refund",
                (Guid id, HttpRequest http, IReturnsDbContext db, IReturnRefundRequester requester,
                    IReturnRefundEvidenceReader evidenceReader, CancellationToken ct) =>
                    HandleAsync(id, http, db, requester, evidenceReader, ct))
            .RequireAuthorization("BackOffice");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(Guid id, HttpRequest http, IReturnsDbContext db,
        IReturnRefundRequester requester, IReturnRefundEvidenceReader evidenceReader,
        CancellationToken cancellationToken)
    {
        var idempotencyKey = http.Headers["Idempotency-Key"].FirstOrDefault()?.Trim();
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 128)
            return Results.Problem("هدر Idempotency-Key الزامی و حداکثر ۱۲۸ کاراکتر است.",
                statusCode: StatusCodes.Status400BadRequest);

        var request = await db.Set<ReturnRequest>()
            .Include(candidate => candidate.Lines)
            .FirstOrDefaultAsync(candidate => candidate.Id == new Domain.ReturnRequests.StronglyTypeds.ReturnRequestId(id),
                cancellationToken);
        if (request is null) throw DomainException.NotFound(ErrorCodes.ReturnLineInvalid, "درخواست مرجوعی پیدا نشد.");

        if (request.Status == ReturnStatus.Refunded)
        {
            var persisted = await evidenceReader.FindAsync(request.Id.Value, cancellationToken);
            return persisted is null ? RefundReturnEndpoint.FinancialConfirmationRequired() : Results.Accepted(value: persisted);
        }

        if (request.Status != ReturnStatus.Inspected)
            throw DomainException.Conflict(ErrorCodes.ReturnInvalidTransition,
                "پیش از درخواست بازپرداخت باید مرجوعی بازرسی و مبلغ آن تأیید شود.");

        var destination = request.Destination switch
        {
            RefundDestination.Wallet => "Wallet",
            RefundDestination.OriginalGateway => "OriginalGateway",
            _ => string.Empty
        };
        if (string.IsNullOrEmpty(destination) || request.TotalRefund <= 0)
            return RefundReturnEndpoint.FinancialConfirmationRequired();

        var result = await requester.RequestAsync(new ReturnRefundRequest(
            request.Id.Value,
            request.OrderId,
            request.CustomerId,
            request.TotalRefund,
            request.CurrencyCode,
            destination,
            idempotencyKey), cancellationToken);
        if (result.ErrorCode is not null)
            return result.ErrorCode == ErrorCodes.IdempotencyKeyReused
                ? Results.Problem("برای این مرجوعی درخواست بازپرداخت متفاوتی ثبت شده است.",
                    statusCode: StatusCodes.Status409Conflict,
                    extensions: new Dictionary<string, object?> { ["code"] = ErrorCodes.IdempotencyKeyReused })
                : RefundReturnEndpoint.FinancialConfirmationRequired();
        if (result.Refund is null) return RefundReturnEndpoint.FinancialConfirmationRequired();

        // Accepted means the explicit financial request is registered. It does not finalize the return.
        return Results.Accepted(value: result.Refund);
    }
}
