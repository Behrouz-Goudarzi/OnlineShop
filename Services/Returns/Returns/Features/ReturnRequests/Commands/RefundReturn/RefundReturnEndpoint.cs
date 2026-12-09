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

/// <summary>Finalizes a return only after a read-only Payments query proves the matching refund.</summary>
internal static class RefundReturnEndpoint
{
    internal static IEndpointRouteBuilder MapRefundReturnEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/admin/returns/{id:guid}/refund",
                (Guid id, IReturnsDbContext db, IReturnRefundEvidenceReader paymentRefunds, CancellationToken ct) =>
                    HandleAsync(id, db, paymentRefunds, ct))
            .RequireAuthorization("BackOffice");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(Guid id, IReturnsDbContext db,
        IReturnRefundEvidenceReader paymentRefunds, CancellationToken cancellationToken)
    {
        // Tracked read: Query<T>() is AsNoTracking, so MarkRefunded would never be saved.
        var request = await db.Set<ReturnRequest>()
            .Include(candidate => candidate.Lines)
            .FirstOrDefaultAsync(candidate => candidate.Id == new Domain.ReturnRequests.StronglyTypeds.ReturnRequestId(id),
                cancellationToken);
        if (request is null) throw DomainException.NotFound(ErrorCodes.ReturnLineInvalid, "درخواست مرجوعی پیدا نشد.");

        // Historical replay is read-only and is not represented as new Payments confirmation.
        if (request.Status == ReturnStatus.Refunded)
            return Results.Ok(request.ToResponse(DateTimeOffset.UtcNow));

        if (request.Status != ReturnStatus.Inspected)
            throw DomainException.Conflict(ErrorCodes.ReturnInvalidTransition,
                "پیش از نهایی‌سازی باید مرجوعی بازرسی و مبلغ آن تأیید شود.");

        var evidence = await paymentRefunds.FindAsync(request.Id.Value, cancellationToken);
        var destination = request.Destination switch
        {
            RefundDestination.Wallet => "Wallet",
            RefundDestination.OriginalGateway => "OriginalGateway",
            _ => string.Empty
        };
        if (string.IsNullOrEmpty(destination) || request.TotalRefund <= 0
            || evidence is null || evidence.Status != "Succeeded"
            || evidence.ReturnRequestId != request.Id.Value
            || evidence.OrderId != request.OrderId
            || evidence.RecipientId != request.CustomerId
            || evidence.Amount != request.TotalRefund
            || !string.Equals(evidence.Currency, request.CurrencyCode, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(evidence.RequestedDestination, destination, StringComparison.Ordinal)
            || !string.Equals(evidence.ActualDestination, destination, StringComparison.Ordinal)
            || evidence.CompletedAt is null)
            return FinancialConfirmationRequired();

        request.MarkRefunded($"payments-refund:{evidence.RefundId:N}");
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw DomainException.Conflict(ErrorCodes.ConcurrencyConflict,
                "درخواست مرجوعی هم‌زمان تغییر کرده است؛ وضعیت فعلی را دوباره بررسی کنید.");
        }
        return Results.Ok(request.ToResponse(DateTimeOffset.UtcNow));
    }

    internal static IResult FinancialConfirmationRequired() => Results.Problem(
        title: "بازپرداخت نهایی نشد",
        detail: "نهایی‌کردن مرجوعی تا تأیید نتیجهٔ مالی در دسترس نیست.",
        statusCode: StatusCodes.Status409Conflict,
        extensions: new Dictionary<string, object?>
        {
            ["code"] = ErrorCodes.ReturnFinancialConfirmationRequired
        });
}
