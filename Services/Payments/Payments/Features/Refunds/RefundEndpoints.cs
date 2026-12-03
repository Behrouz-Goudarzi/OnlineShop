using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Payments.Domain.Refunds;
using OnlineShop.Services.Payments.Domain.Refunds.Enumerations;
using OnlineShop.Services.Payments.Persistence;

namespace OnlineShop.Services.Payments.Features.Refunds;

internal sealed record CreateRefundRequest(Guid OrderId, decimal Amount, string? Currency, string? Destination, string? Reason);

internal sealed record RefundResponse(Guid Id, Guid OrderId, decimal Amount, string Currency, string Destination,
    string Status, string? Reference, string? FailureReason, string Reason, DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt);

/// <summary>
/// Back-office refunds. The `Idempotency-Key` header is required (D-15): a retried click returns the
/// first refund instead of paying the customer twice.
/// </summary>
internal static class RefundEndpoints
{
    internal static IEndpointRouteBuilder MapRefundEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("/api/payments/refunds").RequireAuthorization("BackOffice");
        admin.MapPost("", CreateAsync).WithName("CreateRefund");
        admin.MapGet("", ListAsync).WithName("ListRefunds");
        return endpoints;
    }

    private static async Task<IResult> CreateAsync(CreateRefundRequest request, HttpRequest httpRequest,
        RefundService refunds, CancellationToken cancellationToken)
    {
        var key = httpRequest.Headers["Idempotency-Key"].FirstOrDefault()?.Trim();
        if (string.IsNullOrWhiteSpace(key) || key.Length > 128)
            return Results.Problem("هدر Idempotency-Key الزامی و حداکثر ۱۲۸ کاراکتر است.",
                statusCode: StatusCodes.Status400BadRequest);
        if (request.OrderId == Guid.Empty)
            return Results.Problem("شناسه سفارش معتبر نیست.", statusCode: StatusCodes.Status400BadRequest);

        var destination = RefundDestination.Wallet;
        if (request.Destination is not null)
        {
            if (!Enum.TryParse<RefundDestination>(request.Destination, true, out var parsed)
                || !Enum.IsDefined(parsed))
                return Results.Problem("مقصد بازپرداخت معتبر نیست.", statusCode: StatusCodes.Status400BadRequest);

            destination = parsed;
        }

        var outcome = await refunds.RefundAsync(request.OrderId, request.Amount, destination, request.Reason ?? string.Empty,
            request.Currency, key, cancellationToken);
        if (outcome.Refund is null)
        {
            var isKeyConflict = outcome.ErrorCode == RefundService.IdempotencyKeyReused;
            return Results.Problem(title: "بازگشت وجه انجام نشد", detail: outcome.Message,
                statusCode: isKeyConflict || outcome.ErrorCode == RefundService.NotPaid
                    || outcome.ErrorCode == RefundService.CurrencyMismatch
                    || outcome.ErrorCode == RefundService.ReconciliationRequired
                    ? StatusCodes.Status409Conflict
                    : StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?> { ["code"] = outcome.ErrorCode });
        }

        return Results.Ok(ToResponse(outcome.Refund));
    }

    private static async Task<IResult> ListAsync(IPaymentsDbContext db, CancellationToken cancellationToken, Guid? orderId = null)
    {
        IQueryable<Refund> query = db.Query<Refund>();
        if (orderId is { } id && id != Guid.Empty) query = query.Where(refund => refund.OrderId == id);

        var rows = await query.OrderByDescending(refund => refund.CreatedAt).Take(200)
            .ToListAsync(cancellationToken);
        return Results.Ok(rows.Select(ToResponse).ToArray());
    }

    private static RefundResponse ToResponse(Refund refund) =>
        new(refund.Id.Value, refund.OrderId, refund.Amount, refund.Currency, refund.Destination.ToString(),
            refund.Status.ToString(), refund.Reference, refund.FailureReason, refund.Reason, refund.CreatedAt,
            refund.CompletedAt);
}
