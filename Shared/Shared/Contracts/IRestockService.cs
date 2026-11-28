namespace OnlineShop.Shared.Contracts;

public sealed record RestockLine(Guid ProductId, decimal Quantity);

/// <summary>
/// Writes returned goods back into stock as append-only ledger movements. Returns never writes the
/// inventory tables itself; it asks for a restock and the inventory module records it.
/// </summary>
public interface IRestockService
{
    /// <summary>
    /// Idempotent per (returnId, productId): a retried refund does not double the stock.
    /// Returns the number of ledger rows written.
    /// </summary>
    Task<int> RestockAsync(Guid returnId, IReadOnlyCollection<RestockLine> lines, string reason,
        CancellationToken cancellationToken = default);
}
