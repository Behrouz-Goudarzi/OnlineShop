namespace OnlineShop.Shared.Contracts;

/// <summary>
/// How many payments are still waiting for a gateway answer. Accounting asks before it closes a
/// fiscal period, so a closing cannot leave an unposted sale behind (§7).
/// </summary>
public interface IPendingPaymentReader
{
    Task<int> CountPendingAsync(DateTimeOffset upTo, CancellationToken cancellationToken = default);
}
