using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OnlineShop.Services.Payments.Domain.Transactions;
using OnlineShop.Services.Payments.Persistence;

namespace OnlineShop.Services.Payments.Features.Verification;

internal sealed record GatewayCallbackRow(Guid Id, string Token, string? Status, string Outcome, DateTimeOffset ReceivedAt,
    string RawBody);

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

        admin.MapPost("/verify-pending", async (IServiceProvider services, IOptions<PaymentsOptions> options,
            CancellationToken ct) =>
        {
            var settled = await PaymentVerificationWorker.VerifyPendingAsync(services, options.Value, ct);
            return Results.Ok(new { settled });
        }).WithName("VerifyPendingPayments");

        return endpoints;
    }
}
