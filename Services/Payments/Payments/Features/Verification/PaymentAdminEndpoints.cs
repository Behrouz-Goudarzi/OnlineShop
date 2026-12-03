using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OnlineShop.Services.Payments.Domain.Transactions;
using OnlineShop.Services.Payments.Domain.Transactions.Enumerations;
using OnlineShop.Services.Payments.Persistence;

namespace OnlineShop.Services.Payments.Features.Verification;

internal sealed record GatewayCallbackRow(Guid Id, string Token, string? Status, string Outcome, DateTimeOffset ReceivedAt,
    string RawBody);

internal sealed record RejectedRefundRegistrationRow(Guid OrderId, Guid PaymentTransactionId, decimal Amount,
    string Currency, DateTimeOffset OccurredAt, string RecordedReason);

internal sealed record RejectedRefundRegistrationPage(IReadOnlyList<RejectedRefundRegistrationRow> Items,
    int Page, int PageSize, long TotalCount, int TotalPages);

/// <summary>
/// Support tooling: the callback audit trail and a manual "ask the provider now" sweep for a payment
/// whose callback never arrived.
/// </summary>
internal static class PaymentAdminEndpoints
{
    internal static IEndpointRouteBuilder MapPaymentAdminEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("/api/payments").RequireAuthorization("BackOffice");

        admin.MapGet("/callbacks", async (IPaymentsDbContext db, CancellationToken ct, Guid? orderId = null) =>
        {
            IQueryable<GatewayCallback> query = db.Query<GatewayCallback>();
            if (orderId is { } id && id != Guid.Empty)
            {
                var tokens = db.Query<PaymentTransaction>()
                    .Where(transaction => transaction.OrderId == id)
                    .Select(transaction => transaction.Token);
                query = query.Where(callback => tokens.Contains(callback.Token));
            }

            var rows = await query.OrderByDescending(callback => callback.ReceivedAt).Take(200)
                .Select(callback => new GatewayCallbackRow(callback.Id.Value, callback.Token, callback.Status,
                    callback.Outcome, callback.ReceivedAt, callback.RawBody))
                .ToListAsync(ct);
            return Results.Ok(rows);
        }).WithName("GetGatewayCallbacks");

        admin.MapGet("/refund-registration-rejections", async (IPaymentsDbContext db, CancellationToken ct,
            int page = 1, int pageSize = 20) =>
        {
            pageSize = Math.Clamp(pageSize, 1, 100);
            page = Math.Max(page, 1);
            var rejectedOutcomes = db.Query<GatewayCallback>()
                .Where(callback => callback.Outcome == "overpaid:refund-not-registered"
                    || callback.Outcome == "verified:overpaid:refund-not-registered")
                .GroupBy(callback => callback.Token)
                .Select(group => new { Token = group.Key, OccurredAt = group.Max(callback => callback.ReceivedAt) });
            var query = from audit in rejectedOutcomes
                        join payment in db.Query<PaymentTransaction>() on audit.Token equals payment.Token
                        where payment.Status == PaymentTransactionStatus.Succeeded
                        select new
                        {
                            payment.OrderId,
                            PaymentTransactionId = payment.Id,
                            payment.Token,
                            payment.Amount,
                            payment.Currency,
                            audit.OccurredAt
                        };

            var totalCount = await query.LongCountAsync(ct);
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Clamp(page, 1, totalPages);
            var paymentRows = await query
                .OrderByDescending(payment => payment.OccurredAt)
                .ThenByDescending(payment => payment.PaymentTransactionId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct);

            var tokens = paymentRows.Select(payment => payment.Token).ToArray();
            var audits = await db.Query<GatewayCallback>()
                .Where(callback => tokens.Contains(callback.Token)
                    && (callback.Outcome == "overpaid:refund-not-registered"
                        || callback.Outcome == "verified:overpaid:refund-not-registered"))
                .OrderByDescending(callback => callback.ReceivedAt)
                .Select(callback => new { callback.Token, callback.ReceivedAt, callback.Outcome })
                .ToListAsync(ct);
            var latestAuditByToken = audits.GroupBy(audit => audit.Token)
                .ToDictionary(group => group.Key, group => group.First());
            var rows = paymentRows.Select(payment =>
            {
                var audit = latestAuditByToken[payment.Token];
                return new RejectedRefundRegistrationRow(payment.OrderId, payment.PaymentTransactionId.Value,
                    payment.Amount, payment.Currency, audit.ReceivedAt, audit.Outcome);
            }).ToArray();

            return Results.Ok(new RejectedRefundRegistrationPage(rows, page, pageSize, totalCount, totalPages));
        }).WithName("GetRejectedOverpaymentRefundRegistrations");

        admin.MapPost("/verify-pending", async (IServiceProvider services, IOptions<PaymentsOptions> options,
            CancellationToken ct) =>
        {
            var settled = await PaymentVerificationWorker.VerifyPendingAsync(services, options.Value, ct);
            return Results.Ok(new { settled });
        }).WithName("VerifyPendingPayments");

        return endpoints;
    }
}
