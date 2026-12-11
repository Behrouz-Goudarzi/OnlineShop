using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OnlineShop.Services.Payments.Domain.Refunds.Enumerations;
using OnlineShop.Services.Payments.Domain.Transactions;
using OnlineShop.Services.Payments.Domain.Transactions.Enumerations;
using OnlineShop.Services.Payments.Features.Refunds;
using OnlineShop.Services.Payments.Infrastructure;
using OnlineShop.Services.Payments.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Payments.Features.Verification;

internal sealed record VerificationCallResult(GatewayVerification? Response, bool IsTransientFailure)
{
    internal static VerificationCallResult Received(GatewayVerification response) => new(response, false);
    internal static VerificationCallResult TransientFailure() => new(null, true);
}

/// <summary>
/// A payment whose callback never arrives must not leave a paid order stuck. This job asks the
/// provider directly after <see cref="PaymentsOptions.VerifyAfterMinutes"/>, settles what the provider
/// confirms, requests a wallet refund for a double payment, and fails what was abandoned.
/// </summary>
internal sealed class PaymentVerificationWorker(IServiceScopeFactory scopes, IOptions<PaymentsOptions> options,
    ILogger<PaymentVerificationWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                await VerifyPendingAsync(scope.ServiceProvider, options.Value, stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "Payment verification sweep failed; it will retry on the next tick.");
            }

            try
            {
                await timer.WaitForNextTickAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    /// <summary>Also called from the admin endpoint so support can force a sweep.</summary>
    internal static async Task<int> VerifyPendingAsync(IServiceProvider services, PaymentsOptions settings,
        CancellationToken cancellationToken)
    {
        var db = services.GetRequiredService<PaymentsDbContext>();
        var gateway = services.GetRequiredService<IPaymentGateway>();
        var settler = services.GetRequiredService<IOrderPaymentSettler>();
        var reader = services.GetRequiredService<IOrderPaymentReader>();
        var refunds = services.GetRequiredService<RefundService>();
        var logger = services.GetRequiredService<ILogger<PaymentVerificationWorker>>();

        var now = DateTimeOffset.UtcNow;
        var verifyBefore = now.AddMinutes(-settings.VerifyAfterMinutes);
        var abandonBefore = now.AddMinutes(-settings.AbandonAfterMinutes);

        var pending = await QueryVerificationCandidates(db.Set<PaymentTransaction>().AsNoTracking(), now, verifyBefore)
            .ToListAsync(cancellationToken);

        var touched = 0;
        foreach (var transaction in pending)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var verificationCall = await CallVerifyAsync(gateway, transaction.Token, transaction.Amount,
                cancellationToken);
            if (verificationCall.IsTransientFailure)
            {
                await RecordTransientFailureAsync(db, transaction, DateTimeOffset.UtcNow, cancellationToken);
                continue;
            }
            var verification = verificationCall.Response!;
            // Once the provider has returned a definitive result, finish this one payment even
            // if the HTTP request or worker batch was cancelled while the gateway was responding.
            var resultCancellationToken = CancellationToken.None;
            // Callback and worker use the same Payments lock and re-read. The worker's initial
            // pending list is only a candidate list and may already be stale by the time it runs.
            await using var settlement = await db.Database.BeginTransactionAsync(resultCancellationToken);
            await AcquireOrderLockAsync(db, transaction.OrderId, resultCancellationToken);
            var current = await db.Set<PaymentTransaction>()
                .FirstOrDefaultAsync(item => item.Id == transaction.Id, resultCancellationToken);
            if (current is null || current.Status != PaymentTransactionStatus.Pending)
            {
                await settlement.RollbackAsync(resultCancellationToken);
                continue;
            }

            if (!verification.Paid)
            {
                if (current.CreatedAt <= abandonBefore)
                {
                    current.Fail(verification.Error ?? "abandoned", now);
                    await CompleteStartAttemptAsync(db, current.Id.Value, resultCancellationToken);
                    await db.SaveChangesAsync(resultCancellationToken);
                    await settlement.CommitAsync(resultCancellationToken);
                    touched++;
                }
                else
                    await settlement.RollbackAsync(resultCancellationToken);
                continue;
            }

            var decision = await settler.MarkPaidAsync(current.OrderId, current.Id.Value, current.Amount,
                current.Currency, current.Token, resultCancellationToken);
            if (decision == OrderPaymentSettlementResult.AlreadySettledByDifferentPayment)
            {
                // Only a different, durable Orders attribution is an overpayment. The payment and
                // refund intent commit together; the external wallet call follows that commit.
                var currentOrder = await reader.GetAsync(current.OrderId, null, resultCancellationToken);
                current.Succeed(verification.Reference, now);
                await CompleteStartAttemptAsync(db, current.Id.Value, resultCancellationToken);
                await db.SaveChangesAsync(resultCancellationToken);
                var registration = await refunds.RegisterAsync(current.OrderId, current.Amount,
                    RefundDestination.Wallet, current.Currency, "پرداخت تکراری؛ بازگشت خودکار",
                    $"overpay:{current.Token}", currentOrder?.CustomerId, current.Id.Value, resultCancellationToken);
                var auditOutcome = registration.Outcome.Refund is null
                    ? "verified:overpaid:refund-not-registered"
                    : registration.IsNew
                        ? "verified:overpaid:refund-requested"
                        : "verified:overpaid:refund-existing";
                db.Set<GatewayCallback>().Add(GatewayCallback.Record(current.Token, "verified", null,
                    "{\"source\":\"payment-verification-worker\"}", auditOutcome, now));
                await db.SaveChangesAsync(resultCancellationToken);
                await settlement.CommitAsync(resultCancellationToken);
                if (registration.IsNew)
                    await refunds.ExecuteInitialAfterCommitAsync(registration, resultCancellationToken);
                touched++;
                continue;
            }

            if (decision == OrderPaymentSettlementResult.LegacyAttributionUnknown)
            {
                // Keep the gateway fact, while durably separating it from unknown order settlement.
                // Succeeded removes this attempt from future sweeps; the outcome remains review-only.
                current.Succeed(verification.Reference, now);
                await CompleteStartAttemptAsync(db, current.Id.Value, resultCancellationToken);
                db.Set<GatewayCallback>().Add(GatewayCallback.Record(current.Token, "verified", null,
                    "{\"source\":\"payment-verification-worker\"}",
                    "settlement:attribution-unresolved", now));
                await db.SaveChangesAsync(resultCancellationToken);
                await settlement.CommitAsync(resultCancellationToken);
                touched++;
                continue;
            }

            if (decision is OrderPaymentSettlementResult.SettledByThisPayment
                or OrderPaymentSettlementResult.AlreadySettledByThisPayment)
            {
                try
                {
                    current.Succeed(verification.Reference, now);
                    await CompleteStartAttemptAsync(db, current.Id.Value, resultCancellationToken);
                    db.Set<GatewayCallback>().Add(GatewayCallback.Record(current.Token, "verified", null,
                        "{\"source\":\"payment-verification-worker\"}",
                        decision == OrderPaymentSettlementResult.SettledByThisPayment
                            ? "settled"
                            : "settled:recovered-same-payment", now));
                    await db.SaveChangesAsync(resultCancellationToken);
                    await settlement.CommitAsync(resultCancellationToken);
                }
                catch (Exception exception)
                {
                    LogSettlementGap(logger, exception, current.OrderId, current.Id.Value);
                    throw;
                }
                touched++;
                continue;
            }

            // Invalid amount/currency or a non-payable order is not converted into an overpayment.
            await settlement.RollbackAsync(resultCancellationToken);
        }

        return touched;
    }

    internal static IQueryable<PaymentTransaction> QueryVerificationCandidates(
        IQueryable<PaymentTransaction> transactions, DateTimeOffset now, DateTimeOffset verifyBefore) =>
        transactions
            .Where(transaction => transaction.Status == PaymentTransactionStatus.Pending
                && transaction.CreatedAt <= verifyBefore
                && !transaction.RequiresManualVerification
                && (transaction.NextVerificationAtUtc == null || transaction.NextVerificationAtUtc <= now))
            .OrderBy(transaction => transaction.CreatedAt)
            .Take(100);

    internal static Task<int> RecordTransientFailureAsync(PaymentsDbContext db, PaymentTransaction candidate,
        DateTimeOffset failureCompletedAtUtc, CancellationToken cancellationToken)
    {
        var completedRetries = candidate.CompletedVerificationRetries
            + (candidate.NextVerificationAtUtc is null ? 0 : 1);
        var nextVerificationAtUtc = VerificationRetryPolicy.GetNextRetryAtUtc(completedRetries,
            failureCompletedAtUtc);
        var requiresManualVerification = VerificationRetryPolicy.DecideAfterTransientFailure(completedRetries)
            == VerificationRetryDecision.ManualVerification;

        return db.Set<PaymentTransaction>()
            .Where(transaction => transaction.Id == candidate.Id
                && transaction.Status == PaymentTransactionStatus.Pending
                && !transaction.RequiresManualVerification
                && transaction.CompletedVerificationRetries == candidate.CompletedVerificationRetries
                && transaction.NextVerificationAtUtc == candidate.NextVerificationAtUtc)
            .ExecuteUpdateAsync(update => update
                .SetProperty(transaction => transaction.CompletedVerificationRetries, completedRetries)
                .SetProperty(transaction => transaction.NextVerificationAtUtc, nextVerificationAtUtc)
                .SetProperty(transaction => transaction.RequiresManualVerification, requiresManualVerification),
                cancellationToken);
    }

    internal static async Task<VerificationCallResult> CallVerifyAsync(IPaymentGateway gateway, string token,
        decimal amount, CancellationToken cancellationToken)
    {
        try
        {
            return VerificationCallResult.Received(
                await gateway.VerifyAsync(token, amount, cancellationToken));
        }
        catch (PaymentGatewayUnavailableException)
        {
            return VerificationCallResult.TransientFailure();
        }
        catch (TimeoutException)
        {
            return VerificationCallResult.TransientFailure();
        }
    }

    private static void LogSettlementGap(ILogger logger, Exception exception, Guid orderId, Guid paymentId) =>
        logger.LogWarning(exception,
            "Payment result persistence failed after Orders committed. SettlementGap {SettlementGap} OrderId {OrderId} PaymentTransactionId {PaymentTransactionId}",
            "orders-committed-payment-pending", orderId, paymentId);

    private static async Task AcquireOrderLockAsync(PaymentsDbContext db, Guid orderId,
        CancellationToken cancellationToken)
    {
        var resource = $"payments.settle.{orderId:N}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @result < 0
            BEGIN
                DECLARE @message nvarchar(400) = CONCAT(N'Could not take the verification settlement lock (code ', @result, N').');
                THROW 51000, @message, 1;
            END
            """, cancellationToken);
    }

    private static async Task CompleteStartAttemptAsync(PaymentsDbContext db, Guid paymentId,
        CancellationToken cancellationToken)
    {
        var attempt = await db.Set<PaymentStartAttempt>()
            .FirstOrDefaultAsync(item => item.Id == paymentId, cancellationToken);
        attempt?.MarkCompleted();
    }
}
