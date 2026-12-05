using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Inventory.Domain.Stock;
using OnlineShop.Services.Inventory.Domain.Stock.Enumerations;
using OnlineShop.Services.Inventory.Features.Outbox;
using OnlineShop.Services.Inventory.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Inventory.Features.Stock;

internal sealed class CancellationRestockService(InventoryDbContext db) : ICancellationRestockService
{
    private const decimal MaxPersistedQuantity = 99999999999999.9999m;

    public async Task<CancellationRestockResult> RegisterAsync(Guid operationId,
        IReadOnlyCollection<RestockLine> lines, string reason, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(operationId, Guid.Empty);
        ArgumentNullException.ThrowIfNull(lines);
        var normalizedReason = reason?.Trim() ?? string.Empty;
        if (normalizedReason.Length is 0 or > 500) throw new ArgumentException("A restock reason is required.", nameof(reason));

        if (lines.Any(line => line.ProductId == Guid.Empty || line.Quantity <= 0 ||
                              line.Quantity > MaxPersistedQuantity || decimal.Round(line.Quantity, 4) != line.Quantity))
            throw new ArgumentException("Restock lines require a product and a positive, storable quantity with at most four decimals.", nameof(lines));

        var requested = lines.GroupBy(line => line.ProductId).OrderBy(group => group.Key)
            .Select(group => new RestockLine(group.Key, group.Sum(line => line.Quantity))).ToArray();
        if (requested.Length == 0 || requested.Any(line => line.Quantity > MaxPersistedQuantity))
            throw new ArgumentException("Restock totals must fit the persisted quantity precision.", nameof(lines));

        var fingerprint = Fingerprint(normalizedReason, requested);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var lockResource = $"inventory.cancel-restock.{operationId:N}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {lockResource}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @result < 0 THROW 51001, 'Cancellation restock operation lock could not be acquired.', 1;
            """, cancellationToken);

        var existing = await db.Set<CancellationRestockReceipt>().AsNoTracking()
            .Include(receipt => receipt.Lines)
            .SingleOrDefaultAsync(receipt => receipt.OperationId == operationId, cancellationToken);
        if (existing is not null)
        {
            await transaction.CommitAsync(cancellationToken);
            return existing.Fingerprint == fingerprint
                ? new CancellationRestockResult(CancellationRestockStatus.Registered,
                    existing.Lines.OrderBy(line => line.ProductId).Select(line => new CancellationRestockLine(line.ProductId, line.Quantity)).ToArray())
                : new CancellationRestockResult(CancellationRestockStatus.OperationConflict, []);
        }

        var locations = new Dictionary<Guid, StockLocationId>();
        foreach (var line in requested)
        {
            var location = await PickLocationAsync(line.ProductId, cancellationToken);
            if (location is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new CancellationRestockResult(CancellationRestockStatus.MissingLocation, []);
            }
            locations.Add(line.ProductId, location.Value);
        }

        var now = DateTimeOffset.UtcNow;
        var receiptLines = requested.Select(line => CancellationRestockReceiptLine.Create(operationId,
            line.ProductId, line.Quantity)).ToArray();
        db.Set<CancellationRestockReceipt>().Add(CancellationRestockReceipt.Create(operationId, fingerprint,
            normalizedReason, now, receiptLines));
        var reference = $"Cancellation {operationId:N}";
        foreach (var line in requested)
        {
            db.Set<StockLedgerEntry>().Add(StockLedgerEntry.Record(CatalogProductId.From(line.ProductId),
                locations[line.ProductId], line.Quantity, StockMovementKind.ReturnRestock, now, reference));
            await InventoryOutbox.QueueBackInStockIfWaitingAsync(db, line.ProductId, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new CancellationRestockResult(CancellationRestockStatus.Registered,
            requested.Select(line => new CancellationRestockLine(line.ProductId, line.Quantity)).ToArray());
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
            }).ToListAsync(cancellationToken);
        var best = balances.OrderByDescending(row => row.Quantity).FirstOrDefault();
        return best is null ? null : new StockLocationId(best.LocationId.Value);
    }

    private static string Fingerprint(string reason, IReadOnlyCollection<RestockLine> lines)
    {
        using var canonical = new MemoryStream();
        using (var writer = new BinaryWriter(canonical, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(reason);
            writer.Write(lines.Count);
            foreach (var line in lines)
            {
                writer.Write(line.ProductId.ToByteArray());
                writer.Write(line.Quantity.ToString("G29", CultureInfo.InvariantCulture));
            }
        }
        return Convert.ToHexString(SHA256.HashData(canonical.ToArray()));
    }
}
