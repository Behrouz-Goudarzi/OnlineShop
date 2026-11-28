using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Inventory.Domain.Stock;
using OnlineShop.Services.Inventory.Domain.Stock.Enumerations;
using OnlineShop.Services.Inventory.Features.Outbox;
using OnlineShop.Services.Inventory.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Inventory.Features.Stock;

/// <summary>
/// Provider for <see cref="IRestockService"/>. Returned goods are booked as inbound ledger rows, so
/// on-hand stays derived from the append-only ledger and the return never writes a balance directly.
/// </summary>
internal sealed class RestockService(InventoryDbContext db) : IRestockService
{
    public async Task<int> RestockAsync(Guid returnId, IReadOnlyCollection<RestockLine> lines, string reason,
        CancellationToken cancellationToken = default)
    {
        if (returnId == Guid.Empty) throw new ArgumentException("A return id is required.", nameof(returnId));
        if (lines.Count == 0) return 0;

        // The reference is the idempotency key: a retried refund finds its own rows and writes nothing.
        var reference = BuildReference(returnId);
        var productIds = lines.Select(line => CatalogProductId.From(line.ProductId)).Distinct().ToArray();
        var alreadyBooked = await db.Set<StockLedgerEntry>()
            .Where(entry => entry.Reference == reference && productIds.Contains(entry.ProductId))
            .Select(entry => entry.ProductId.Value)
            .ToListAsync(cancellationToken);
        var booked = alreadyBooked.ToHashSet();

        var now = DateTimeOffset.UtcNow;
        var written = 0;
        foreach (var line in lines)
        {
            if (line.Quantity <= 0 || booked.Contains(line.ProductId)) continue;

            var locationId = await PickLocationAsync(line.ProductId, cancellationToken);
            if (locationId is null) continue;

            db.Set<StockLedgerEntry>().Add(StockLedgerEntry.Record(CatalogProductId.From(line.ProductId),
                locationId.Value, line.Quantity, StockMovementKind.ReturnRestock, now, reference));
            await InventoryOutbox.QueueBackInStockIfWaitingAsync(db, line.ProductId, cancellationToken);
            written++;
        }

        if (written > 0) await db.SaveChangesAsync(cancellationToken);
        return written;
    }

    private static string BuildReference(Guid returnId) => $"Return {returnId:N}";

    /// <summary>
    /// Restock goes back to the location that holds the most of the product, which is the location the
    /// sale was booked against. A product with no ledger history at all has no location to return to.
    /// </summary>
    private async Task<StockLocationId?> PickLocationAsync(Guid productId, CancellationToken cancellationToken)
    {
        var balances = await db.Set<StockLedgerEntry>()
            .Where(entry => entry.ProductId == CatalogProductId.From(productId))
            .GroupBy(entry => entry.LocationId)
            .Select(group => new
            {
                LocationId = group.Key,
                Quantity = group.Sum(entry => entry.IsInbound ? entry.Quantity.Value : -entry.Quantity.Value)
            })
            .ToListAsync(cancellationToken);

        var best = balances.OrderByDescending(row => row.Quantity).FirstOrDefault();
        return best is null ? null : new StockLocationId(best.LocationId.Value);
    }
}
