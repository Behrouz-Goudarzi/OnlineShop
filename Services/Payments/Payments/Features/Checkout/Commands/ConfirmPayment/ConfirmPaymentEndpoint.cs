using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OnlineShop.Services.Payments.Domain.Refunds.Enumerations;
using OnlineShop.Services.Payments.Domain.Transactions;
using OnlineShop.Services.Payments.Domain.Transactions.Enumerations;
using OnlineShop.Services.Payments.Features.Refunds;
using OnlineShop.Services.Payments.Infrastructure;
using OnlineShop.Services.Payments.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Payments.Features.Checkout.Commands.ConfirmPayment;

internal sealed record ConfirmPaymentRequest(string Token, string? Status, string? Signature);
internal sealed record ConfirmPaymentResponse(Guid OrderId, Guid PaymentId, string Status, bool AlreadySettled, bool Overpaid = false);

internal static class ConfirmPaymentEndpoint
{
    internal static IEndpointRouteBuilder MapConfirmPaymentEndpoint(this IEndpointRouteBuilder endpoints)
    {
        // The gateway returns the buyer to this endpoint, so it cannot require a bearer token.
        endpoints.MapPost("/api/payments/callback", HandleAsync)
            .WithName("ConfirmPayment")
            .AllowAnonymous();
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(ConfirmPaymentRequest request, PaymentsDbContext db,
        IOrderPaymentSettler orders, IOrderPaymentReader orderReader, IPaymentGateway gateway, RefundService refunds,
        ILoggerFactory loggerFactory, CancellationToken ct)
    {
        var logger = loggerFactory.CreateLogger("OnlineShop.Payments.ConfirmPaymentEndpoint");
        // The payload as received, kept for the audit trail. It carries the gateway token and the
        // signature value only; no key or card data ever reaches this endpoint.
        var rawBody = System.Text.Json.JsonSerializer.Serialize(request);
        var receivedAt = DateTimeOffset.UtcNow;

        if (string.IsNullOrWhiteSpace(request.Token))
        {
            Record(db, string.Empty, request, rawBody, "rejected:missing-token", receivedAt);
            await db.SaveChangesAsync(ct);
            return Results.Problem("توکن پرداخت ارسال نشده است.", statusCode: StatusCodes.Status400BadRequest);
        }

        var transaction = await db.Set<PaymentTransaction>()
            .FirstOrDefaultAsync(item => item.Token == request.Token, ct);
        if (transaction is null)
        {
            Record(db, request.Token, request, rawBody, "rejected:unknown-token", receivedAt);
            await db.SaveChangesAsync(ct);
            return Results.NotFound();
        }

        if (!gateway.VerifySignature(request.Token, request.Signature))
        {
            Record(db, request.Token, request, rawBody, "rejected:bad-signature", receivedAt);
            await db.SaveChangesAsync(ct);
            return Results.Problem("امضای بازگشت پرداخت معتبر نیست.", statusCode: StatusCodes.Status400BadRequest);
        }

        var now = DateTimeOffset.UtcNow;
        // A callback that reports a failure settles nothing: it only records the refused attempt, so it
        // needs neither the settlement lock nor a transaction of its own.
        if (!gateway.IsSuccessfulCallback(request.Status))
        {
            transaction.Fail(request.Status, now);
            await CompleteStartAttemptAsync(db, transaction.Id.Value, ct);
            Record(db, request.Token, request, rawBody, "failed:gateway-status", receivedAt);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new ConfirmPaymentResponse(transaction.OrderId, transaction.Id.Value, "failed", false));
        }

        // D-15: a gateway retries a callback, and a buyer double-clicks "pay", so several callbacks for
        // one order can arrive in the same instant. Settlement is serialized per order with a
        // transaction-scoped application lock and the payment is re-read under that lock, so the
        // callbacks that waited answer "already settled" instead of releasing stock, issuing an
        // invoice and posting a sale a second time.
        await using var settlement = await db.Database.BeginTransactionAsync(ct);
        await AcquireOrderLockAsync(db, transaction.OrderId, ct);

        var current = await db.Set<PaymentTransaction>().AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == transaction.Id, ct);
        if (current is null || current.Status != PaymentTransactionStatus.Pending)
        {
            var unresolved = await db.Set<GatewayCallback>().AsNoTracking().AnyAsync(callback =>
                callback.Token == request.Token && callback.Outcome == "settlement:attribution-unresolved", ct);
            Record(db, request.Token, request, rawBody,
                unresolved ? "duplicate:settlement-attribution-unresolved" : "duplicate:already-settled", receivedAt);
            await db.SaveChangesAsync(ct);
            await settlement.CommitAsync(ct);
            if (unresolved)
                return Results.Accepted(value: new ConfirmPaymentResponse(transaction.OrderId, transaction.Id.Value, "review", true));
            return Results.Ok(new ConfirmPaymentResponse(transaction.OrderId, transaction.Id.Value,
                current?.Status == PaymentTransactionStatus.Succeeded ? "paid" : "failed", true));
        }

        var decision = await orders.MarkPaidAsync(transaction.OrderId, current.Id.Value, transaction.Amount,
            transaction.Currency, transaction.Token, ct);
        if (decision == OrderPaymentSettlementResult.AlreadySettledByDifferentPayment)
        {
            // A different, explicitly attributed successful payment is a real overpayment. Preserve
            // the existing request/commit/execute sequence for that distinct transaction.
            var order = await orderReader.GetAsync(transaction.OrderId, null, ct);
            transaction.Succeed(request.Token, now);
            await CompleteStartAttemptAsync(db, transaction.Id.Value, ct);
            // Make the second successful payment visible to the cap query inside this same transaction.
            await db.SaveChangesAsync(ct);
            var registration = await refunds.RegisterAsync(transaction.OrderId, transaction.Amount,
                RefundDestination.Wallet, transaction.Currency, "پرداخت تکراری؛ بازگشت خودکار", $"overpay:{transaction.Token}",
                order?.CustomerId, transaction.Id.Value, ct);
            Record(db, request.Token, request, rawBody,
                registration.Outcome.Refund is null ? "overpaid:refund-not-registered" : "overpaid:refund-requested",
                receivedAt);
            await db.SaveChangesAsync(ct);
            await settlement.CommitAsync(ct);

            // The one-use execution claim exists only on a newly inserted row. Replays and conflicts are read-only.
            if (registration.IsNew)
                await refunds.ExecuteInitialAfterCommitAsync(registration, ct);
            return Results.Ok(new ConfirmPaymentResponse(transaction.OrderId, transaction.Id.Value, "paid", false, true));
        }

        if (decision == OrderPaymentSettlementResult.LegacyAttributionUnknown)
        {
            // Gateway confirmation is durable, but an unattributed legacy Paid order is review-only.
            // Completing this gateway attempt prevents the verification sweep from treating the
            // same unresolved payment as a new overpayment on a later pass.
            transaction.Succeed(request.Token, now);
            await CompleteStartAttemptAsync(db, transaction.Id.Value, ct);
            Record(db, request.Token, request, rawBody, "settlement:attribution-unresolved", receivedAt);
            await db.SaveChangesAsync(ct);
            await settlement.CommitAsync(ct);
            return Results.Accepted(value: new ConfirmPaymentResponse(transaction.OrderId, transaction.Id.Value, "review", false));
        }

        if (decision == OrderPaymentSettlementResult.NotPayable)
        {
            Record(db, request.Token, request, rawBody, "rejected:order-not-payable", receivedAt);
            await db.SaveChangesAsync(ct);
            // The audit row is kept even when the answer is a refusal.
            await settlement.CommitAsync(ct);
            return Results.Problem("سفارش قابل تسویه نیست؛ با پشتیبانی تماس بگیرید.",
                statusCode: StatusCodes.Status409Conflict);
        }

        try
        {
            transaction.Succeed(request.Token, now);
            await CompleteStartAttemptAsync(db, transaction.Id.Value, ct);
            Record(db, request.Token, request, rawBody,
                decision == OrderPaymentSettlementResult.SettledByThisPayment
                    ? "settled"
                    : "settled:recovered-same-payment", receivedAt);
            await db.SaveChangesAsync(ct);
            await settlement.CommitAsync(ct);
        }
        catch (Exception exception)
        {
            LogSettlementGap(logger, exception, transaction.OrderId, transaction.Id.Value);
            throw;
        }
        return Results.Ok(new ConfirmPaymentResponse(transaction.OrderId, transaction.Id.Value, "paid",
            decision == OrderPaymentSettlementResult.AlreadySettledByThisPayment));
    }

    /// <summary>
    /// Serializes the settlement of one order. <c>sp_getapplock</c> holds the lock for the lifetime of
    /// the surrounding transaction, so the payment row, the gateway callback row and everything the
    /// settlement triggers elsewhere are written as one unit, and a duplicate callback can never
    /// interleave with the one that is settling.
    /// </summary>
    private static async Task AcquireOrderLockAsync(PaymentsDbContext db, Guid orderId, CancellationToken cancellationToken)
    {
        var resource = $"payments.settle.{orderId:N}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @result < 0
            BEGIN
                DECLARE @message nvarchar(400) = CONCAT(N'Could not take the settlement lock (code ', @result, N').');
                THROW 51000, @message, 1;
            END
            """, cancellationToken);
    }

    private static void Record(IPaymentsDbContext db, string token, ConfirmPaymentRequest request, string rawBody,
        string outcome, DateTimeOffset receivedAt) =>
        db.Set<GatewayCallback>().Add(GatewayCallback.Record(token, request.Status, request.Signature, rawBody, outcome,
            receivedAt));

    private static void LogSettlementGap(ILogger logger, Exception exception, Guid orderId, Guid paymentId) =>
        logger.LogWarning(exception,
            "Payment result persistence failed after Orders committed. SettlementGap {SettlementGap} OrderId {OrderId} PaymentTransactionId {PaymentTransactionId}",
            "orders-committed-payment-pending", orderId, paymentId);

    private static async Task CompleteStartAttemptAsync(IPaymentsDbContext db, Guid paymentId,
        CancellationToken cancellationToken)
    {
        var attempt = await db.Set<PaymentStartAttempt>()
            .FirstOrDefaultAsync(item => item.Id == paymentId, cancellationToken);
        attempt?.MarkCompleted();
    }

}
