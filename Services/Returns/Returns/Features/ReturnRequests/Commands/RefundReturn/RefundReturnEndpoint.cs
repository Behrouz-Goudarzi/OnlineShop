using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Returns.Domain.ReturnRequests;
using OnlineShop.Services.Returns.Persistence;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Returns.Features.ReturnRequests.Commands.RefundReturn;

/// <summary>
/// The final financial outcome cannot currently be proven by Payments for this return request.
/// Inspected returns therefore remain pending; already-refunded historical records are read-only.
/// </summary>
internal static class RefundReturnEndpoint
{
    internal static IEndpointRouteBuilder MapRefundReturnEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/admin/returns/{id:guid}/refund",
                (Guid id, RefundReturnRequest? body, HttpRequest http, IReturnsDbContext db, CancellationToken ct) =>
                    HandleAsync(id, body, http, db, ct))
            .RequireAuthorization("BackOffice");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(Guid id, RefundReturnRequest? body, HttpRequest http,
        IReturnsDbContext db, CancellationToken cancellationToken)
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

        throw DomainException.Conflict(ErrorCodes.ReturnFinancialConfirmationRequired,
            "نهایی‌کردن مرجوعی تا تأیید نتیجهٔ مالی در دسترس نیست.");
    }
}
