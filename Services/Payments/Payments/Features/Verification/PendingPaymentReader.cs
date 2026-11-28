using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Payments.Domain.Transactions.Enumerations;
using OnlineShop.Services.Payments.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Payments.Features.Verification;

/// <summary>
/// Provider for <see cref="IPendingPaymentReader"/>. Accounting asks before it closes a period, so a
/// closing cannot hide a payment that is still waiting for its gateway answer (§7).
/// </summary>
internal sealed class PendingPaymentReader(PaymentsDbContext db) : IPendingPaymentReader
{
    public Task<int> CountPendingAsync(DateTimeOffset upTo, CancellationToken cancellationToken = default) =>
        db.Set<Domain.Transactions.PaymentTransaction>()
            .CountAsync(transaction => transaction.Status == PaymentTransactionStatus.Pending
                                       && transaction.CreatedAt <= upTo, cancellationToken);
}
