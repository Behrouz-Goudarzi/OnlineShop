using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Inventory.Domain.Stock;
using OnlineShop.Services.Inventory.Domain.Stock.Enumerations;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Inventory.Features.Stock;

/// <summary>On-hand comes from the ledger; active, unexpired holds are subtracted to get sellable stock.</summary>
internal sealed class StockAvailabilityReader(IInventoryDbContext db) : IStockAvailabilityReader
{
    public async Task<ProductStock> GetAsync(Guid productId, CancellationToken cancellationToken = default) =>
        (await GetAsync([productId], cancellationToken)).TryGetValue(productId, out var stock)
            ? stock
            : new ProductStock(productId, 0, 0);

    public async Task<IReadOnlyDictionary<Guid, ProductStock>> GetAsync(IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken = default)
    {
        var ids = productIds.Where(id => id != Guid.Empty).Distinct().ToArray();
        if (ids.Length == 0) return new Dictionary<Guid, ProductStock>();
        var productKeys = ids.Select(CatalogProductId.From).ToArray();

        var now = DateTimeOffset.UtcNow;
        var onHand = await db.Query<StockLedgerEntry>()
            .Where(entry => productKeys.Contains(entry.ProductId))
            .GroupBy(entry => entry.ProductId)
            .Select(group => new
            {
                ProductId = group.Key,
                Quantity = group.Sum(entry => entry.IsInbound ? entry.Quantity.Value : -entry.Quantity.Value)
            })
            .ToListAsync(cancellationToken);

        var reserved = await db.Query<StockReservation>()
            .Where(hold => productKeys.Contains(hold.ProductId) && hold.Status == ReservationStatus.Active && hold.ExpiresAt > now)
            .GroupBy(hold => hold.ProductId)
            .Select(group => new { ProductId = group.Key, Quantity = group.Sum(hold => hold.Quantity.Value) })
            .ToListAsync(cancellationToken);

        var onHandByProduct = onHand.ToDictionary(row => row.ProductId.Value, row => row.Quantity);
        var reservedByProduct = reserved.ToDictionary(row => row.ProductId.Value, row => row.Quantity);
        return ids.ToDictionary(
            id => id,
            id => new ProductStock(id, onHandByProduct.GetValueOrDefault(id), reservedByProduct.GetValueOrDefault(id)));
    }
}
