using Microsoft.EntityFrameworkCore;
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
/// gateway refusal falls back to the wallet instead of losing the customer's money.
/// </summary>
internal sealed class RefundService(IPaymentsDbContext db, IPaymentGateway gateway, IOrderPaymentReader orders,
    IWalletService wallets)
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
        if (existing is not null)
            return new RefundOutcome(existing.IsSucceeded, null, null, existing);

        if (amount <= 0)
            return new RefundOutcome(false, AmountInvalid, "مبلغ بازگشت باید بزرگ‌تر از صفر باشد.", null);

        var paidTransactions = await db.Set<PaymentTransaction>()
            .Where(transaction => transaction.OrderId == orderId && transaction.Status == PaymentTransactionStatus.Succeeded)
            .OrderByDescending(transaction => transaction.SettledAt)
            .ToListAsync(cancellationToken);
        var paid = paidTransactions.Sum(transaction => transaction.Amount);
        if (paid <= 0)
            return new RefundOutcome(false, NotPaid, "برای این سفارش پرداخت موفقی ثبت نشده است.", null);

        var alreadyRefunded = await db.Set<Refund>()
            .Where(refund => refund.OrderId == orderId && refund.Status == RefundStatus.Succeeded)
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
        if (destination == RefundDestination.Gateway)
        {
            var result = await gateway.RefundAsync(paidTransactions[0].Token, refund.Amount, cancellationToken);
            if (result.Succeeded)
                refund.Complete(result.Reference, now);
            else
                // The provider refused; the shop still owes the money, so it moves to the wallet.
                refund.FallBackToWallet(result.Error ?? "gateway refund refused", now);
        }
        else
        {
            // §9: the wallet is real now, so the money is credited to the customer's balance with the
            // same key. A missing owner (a guest order) keeps the reference only.
            var credit = await CreditWalletAsync(orderId, refund.Amount, key, cancellationToken);
            refund.Complete(credit, now);
        }

        await db.SaveChangesAsync(cancellationToken);
        return new RefundOutcome(refund.IsSucceeded, null, null, refund);
    }

    /// <summary>
    /// Moves the money into the wallet of the order's owner. The wallet key mirrors the refund key, so
    /// a retried refund credits once. A failure here is reported but never loses the refund row: the
    /// back office can retry the credit from the wallet ledger.
    /// </summary>
    private async Task<string> CreditWalletAsync(Guid orderId, decimal amount, string key,
        CancellationToken cancellationToken)
    {
        var order = await orders.GetAsync(orderId, null, cancellationToken);
        if (order?.CustomerId is not { } customerId || customerId == Guid.Empty)
            return $"wallet:{key}";

        var movement = await wallets.CreditAsync(customerId, amount, "بازگشت وجه سفارش", $"refund:{key}",
            $"refund:{key}", cancellationToken);
        return movement.Succeeded ? $"wallet:{key}" : $"wallet-pending:{key}";
    }
}
