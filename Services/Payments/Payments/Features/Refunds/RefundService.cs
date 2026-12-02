using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OnlineShop.Services.Payments.Domain.Refunds;
using OnlineShop.Services.Payments.Domain.Refunds.Enumerations;
using OnlineShop.Services.Payments.Domain.Transactions;
using OnlineShop.Services.Payments.Domain.Transactions.Enumerations;
using OnlineShop.Services.Payments.Infrastructure;
using OnlineShop.Services.Payments.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Payments.Features.Refunds;

internal sealed record RefundOutcome(bool Succeeded, string? ErrorCode, string? Message, Refund? Refund);

/// <summary>
/// The one place money goes back. It is idempotent by key, it never refunds more than was paid, and a
/// a definite gateway refusal may fall back to a confirmed wallet credit instead of losing the customer's money.
/// </summary>
internal sealed class RefundService(PaymentsDbContext db, IPaymentGateway gateway, IOrderPaymentReader orders,
    RefundCompletionService completion, ILogger<RefundService> logger)
{
    internal const string AlreadyRefunded = "payment.already_refunded";
    internal const string NotPaid = "payment.not_paid";
    internal const string AmountInvalid = "payment.refund_amount_invalid";

    public async Task<RefundOutcome> RefundAsync(Guid orderId, decimal amount, RefundDestination destination,
        string reason, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        var key = idempotencyKey.Trim();

        // D-15: the same key returns the original result, whatever the body says.
        var existing = await db.Set<Refund>().FirstOrDefaultAsync(refund => refund.IdempotencyKey == key, cancellationToken);
        var replay = await ReplayExistingAsync(existing, cancellationToken);
        if (replay is not null) return replay;

        if (amount <= 0)
            return new RefundOutcome(false, AmountInvalid, "مبلغ بازگشت باید بزرگ‌تر از صفر باشد.", null);

        // §13.5/D-14: two tabs asking for a refund of the same order must not both pass the cap check.
        // The read-check-write below runs under a transaction-scoped application lock per order, so the
        // second request sees the first one's row instead of racing it; the lock ends with the
        // transaction, so a refusal or a failure releases it without leaving the order locked.
        // A caller that already owns a transaction (the payment callback, which settles and refunds as
        // one unit) keeps it: the refund joins that unit of work instead of failing on a nested one.
        var ownsTransaction = db.Database.CurrentTransaction is null;
        var refundTransaction = ownsTransaction ? await db.Database.BeginTransactionAsync(cancellationToken) : null;
        await using var refundScope = refundTransaction;
        await AcquireOrderLockAsync(orderId, cancellationToken);

        // Another request with this key may have committed while this request waited for the
        // per-order lock. Replay it before the cap check so same-key requests return the same row.
        existing = await db.Set<Refund>().FirstOrDefaultAsync(refund => refund.IdempotencyKey == key,
            cancellationToken);
        replay = await ReplayExistingAsync(existing, cancellationToken);
        if (replay is not null) return replay;

        var paidTransactions = await db.Set<PaymentTransaction>()
            .Where(transaction => transaction.OrderId == orderId && transaction.Status == PaymentTransactionStatus.Succeeded)
            .OrderByDescending(transaction => transaction.SettledAt)
            .ToListAsync(cancellationToken);
        var paid = paidTransactions.Sum(transaction => transaction.Amount);
        if (paid <= 0)
            return new RefundOutcome(false, NotPaid, "برای این سفارش پرداخت موفقی ثبت نشده است.", null);

        var alreadyRefunded = await db.Set<Refund>()
            // Requested refunds still represent an unresolved liability and reserve the refundable cap.
            .Where(refund => refund.OrderId == orderId && refund.Status != RefundStatus.Failed)
            .SumAsync(refund => refund.Amount, cancellationToken);

        var currency = paidTransactions[0].Currency;
        var refund = Refund.Request(orderId, paidTransactions[0].Id.Value, amount, currency, destination, reason, key,
            DateTimeOffset.UtcNow);
        try
        {
            refund.EnsureWithinPaid(paid, alreadyRefunded);
        }
        catch (InvalidOperationException failure)
        {
            return new RefundOutcome(false, AlreadyRefunded, failure.Message, null);
        }

        db.Set<Refund>().Add(refund);
        var now = DateTimeOffset.UtcNow;
        GatewayRefund? gatewayResult = null;
        if (destination == RefundDestination.Gateway)
        {
            try
            {
                gatewayResult = await gateway.RefundAsync(paidTransactions[0].Token, refund.Amount, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                gatewayResult = GatewayRefund.Unknown("Gateway refund outcome is unknown.");
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Gateway refund outcome is unknown; refund remains pending.");
                gatewayResult = GatewayRefund.Unknown("Gateway refund outcome is unknown.");
            }
        }

        // After an external refund attempt, complete the reconciliation path even if the HTTP caller
        // disconnected; gateway cancellation is recorded as unknown above, never as a decline.
        var settlementToken = cancellationToken.IsCancellationRequested ? CancellationToken.None : cancellationToken;
        Guid? customerId = null;
        if (destination == RefundDestination.Wallet || gatewayResult?.Status == GatewayRefundStatus.Declined)
            customerId = (await orders.GetAsync(orderId, null, settlementToken))?.CustomerId;

        var completionResult = await completion.CompleteAsync(refund, customerId, gatewayResult, now,
            settlementToken);

        // Once a gateway or wallet operation may have run, persist the unresolved liability even if
        // the HTTP caller disconnected. The same idempotency key prevents a second money movement.
        var persistenceToken = cancellationToken.IsCancellationRequested ? CancellationToken.None : cancellationToken;
        await db.SaveChangesAsync(persistenceToken);
        if (refundTransaction is not null) await refundTransaction.CommitAsync(persistenceToken);
        return new RefundOutcome(completionResult.Succeeded, completionResult.ErrorCode,
            completionResult.Message, refund);
    }

    private async Task<RefundOutcome?> ReplayExistingAsync(Refund? existing,
        CancellationToken cancellationToken)
    {
        if (existing is null) return null;
        if (existing.IsSucceeded || existing.Destination == RefundDestination.Gateway)
            return new RefundOutcome(existing.IsSucceeded, null, null, existing);

        // Wallet movements are idempotent by this same key. Retrying a pending wallet credit can
        // recover a response lost after the wallet committed, without creating a second movement.
        var owner = await orders.GetAsync(existing.OrderId, null, cancellationToken);
        var replay = await completion.CompleteAsync(existing, owner?.CustomerId, null,
            DateTimeOffset.UtcNow, cancellationToken);
        var replaySaveToken = cancellationToken.IsCancellationRequested ? CancellationToken.None : cancellationToken;
        await db.SaveChangesAsync(replaySaveToken);
        return new RefundOutcome(replay.Succeeded, replay.ErrorCode, replay.Message, existing);
    }

    /// <summary>
    /// Serializes the money path for one order. <c>sp_getapplock</c> holds the lock for the lifetime of
    /// the surrounding transaction, so the refund rows and the wallet credit are written as one unit.
    /// </summary>
    private async Task AcquireOrderLockAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var resource = $"payments.refund.{orderId:N}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @result < 0
            BEGIN
                DECLARE @message nvarchar(400) = CONCAT(N'Could not take the refund lock (code ', @result, N').');
                THROW 51000, @message, 1;
            END
            """, cancellationToken);
    }

}
