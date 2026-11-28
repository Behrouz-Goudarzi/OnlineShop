using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Inventory.Domain.Stock;
using OnlineShop.Services.Inventory.Domain.Stock.Enumerations;
using OnlineShop.Services.Inventory.Features.Outbox;
using OnlineShop.Services.Inventory.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Inventory.Features.Stock;

/// <summary>
/// Provider for <see cref="IInventoryReservationService"/>. The check and the insert run inside one
/// serializable transaction, so two orders racing for the last unit cannot both pass the check.
/// </summary>
internal sealed class InventoryReservationService(InventoryDbContext db, IOptions<InventoryOptions> options)
    : IInventoryReservationService
{
    public async Task<InventoryReservationResult> ReserveAsync(InventoryReservationRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Lines.Count == 0)
            return new InventoryReservationResult(false, request.OrderId, "سفارش هیچ قلمی ندارد.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        // §4/D-17: two checkouts that race for the same product must queue, not deadlock. A
        // serializable read followed by an insert is a lock-conversion deadlock waiting to happen
        // (both sides take a shared range lock and then want to upgrade it to insert inside the
        // range), so the products are locked first with a transaction-scoped application lock, taken
        // in a stable order so two orders that share products never wait on each other in a cycle.
        // Nothing is read before the lock is held, or the reader would already own a shared lock and
        // the wait would form the very cycle the lock exists to prevent. The lock is released by the
        // commit or the rollback below.
        await AcquireProductLocksAsync(request.Lines.Select(line => line.ProductId), cancellationToken);

        // A retried request for the same order keeps the holds it already owns.
        if (await db.Set<StockReservation>().AnyAsync(hold => hold.OrderId == request.OrderId, cancellationToken))
        {
            await transaction.CommitAsync(cancellationToken);
            return new InventoryReservationResult(true, request.OrderId);
        }

        var now = DateTimeOffset.UtcNow;
        var ids = request.Lines.Select(line => line.ProductId).Distinct().ToArray();
        var productKeys = ids.Select(CatalogProductId.From).ToArray();

        var onHand = await db.Set<StockLedgerEntry>()
            .Where(entry => productKeys.Contains(entry.ProductId))
            .GroupBy(entry => entry.ProductId)
            .Select(group => new
            {
                ProductId = group.Key,
                Quantity = group.Sum(entry => entry.IsInbound ? entry.Quantity.Value : -entry.Quantity.Value)
            })
            .ToListAsync(cancellationToken);

        var reserved = await db.Set<StockReservation>()
            .Where(hold => productKeys.Contains(hold.ProductId) && hold.Status == ReservationStatus.Active && hold.ExpiresAt > now)
            .GroupBy(hold => hold.ProductId)
            .Select(group => new { ProductId = group.Key, Quantity = group.Sum(hold => hold.Quantity.Value) })
            .ToListAsync(cancellationToken);

        var onHandByProduct = onHand.ToDictionary(row => row.ProductId.Value, row => row.Quantity);
        var reservedByProduct = reserved.ToDictionary(row => row.ProductId.Value, row => row.Quantity);
        foreach (var line in request.Lines)
        {
            var available = onHandByProduct.GetValueOrDefault(line.ProductId) - reservedByProduct.GetValueOrDefault(line.ProductId);
            if (line.Quantity <= 0 || line.Quantity > available)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new InventoryReservationResult(false, request.OrderId,
                    "موجودی کافی برای تکمیل این سفارش وجود ندارد. مقدار سفارش را کاهش دهید.");
            }
        }

        foreach (var line in request.Lines)
            db.Set<StockReservation>().Add(StockReservation.Create(request.OrderId,
                CatalogProductId.From(line.ProductId), line.Quantity, request.ExpiresAt, now));

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new InventoryReservationResult(true, request.OrderId);
    }

    public async Task ReleaseAsync(Guid orderId, string reason, CancellationToken cancellationToken = default)
    {
        var holds = await db.Set<StockReservation>()
            .Where(hold => hold.OrderId == orderId && hold.Status == ReservationStatus.Active)
            .ToListAsync(cancellationToken);
        if (holds.Count == 0) return;

        var now = DateTimeOffset.UtcNow;
        foreach (var hold in holds) hold.Release(now);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task ConsumeAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var holds = await db.Set<StockReservation>()
            .Where(hold => hold.OrderId == orderId && hold.Status == ReservationStatus.Active)
            .ToListAsync(cancellationToken);
        if (holds.Count == 0) return;

        var now = DateTimeOffset.UtcNow;
        var threshold = options.Value.LowStockThreshold;
        foreach (var hold in holds)
        {
            // Read the shelf before writing this sale: the query is no-tracking, so a row added in this
            // loop would not be visible to it.
            var onHand = await db.Query<StockLedgerEntry>()
                .Where(entry => entry.ProductId == hold.ProductId)
                .SumAsync(entry => entry.IsInbound ? entry.Quantity.Value : -entry.Quantity.Value, cancellationToken);

            // Stock is held globally, so the sale is booked against the location that actually holds it.
            var locationId = await PickLocationAsync(hold.ProductId.Value, cancellationToken);
            if (locationId is { } location)
                db.Set<StockLedgerEntry>().Add(StockLedgerEntry.Record(hold.ProductId, location,
                    -hold.Quantity.Value, StockMovementKind.RetailSale, now, $"Order {orderId:N}"));
            hold.Consume(now);

            // The sale is the moment the shelf actually drops, so the low-stock alert is decided here.
            InventoryOutbox.QueueLowStock(db, hold.ProductId.Value, onHand - hold.Quantity.Value, threshold);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> ReleaseExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var expired = await db.Set<StockReservation>()
            .Where(hold => hold.Status == ReservationStatus.Active && hold.ExpiresAt <= now)
            .ToListAsync(cancellationToken);
        if (expired.Count == 0) return 0;

        foreach (var hold in expired) hold.Release(now);
        await db.SaveChangesAsync(cancellationToken);
        return expired.Count;
    }

    /// <summary>
    /// Takes a transaction-scoped exclusive application lock per product. SQL Server releases it when
    /// the surrounding transaction commits or rolls back, so a failed or abandoned checkout never
    /// leaves the product locked. Products are locked in ascending order: two multi-line orders that
    /// share a product therefore wait in the same order instead of deadlocking on each other's locks.
    /// </summary>
    private async Task AcquireProductLocksAsync(IEnumerable<Guid> productIds, CancellationToken cancellationToken)
    {
        foreach (var productId in productIds.Distinct().OrderBy(id => id))
        {
            var resource = $"inventory.reservation.{productId:N}";
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                DECLARE @result int;
                EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                    @LockOwner = 'Transaction', @LockTimeout = 15000;
                IF @result < 0
                BEGIN
                    DECLARE @message nvarchar(400) = CONCAT(N'Inventory reservation lock could not be acquired (code ', @result, N').');
                    THROW 51000, @message, 1;
                END
                """, cancellationToken);
        }
    }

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
