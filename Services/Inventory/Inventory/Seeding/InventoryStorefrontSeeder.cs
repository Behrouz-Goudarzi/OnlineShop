using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.Inventory.Domain.Locations;
using OnlineShop.Services.Inventory.Domain.Locations.Enumerations;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Inventory.Domain.Stock;
using OnlineShop.Services.Inventory.Domain.Stock.Enumerations;
using OnlineShop.Services.Inventory.Persistence;

namespace OnlineShop.Services.Inventory.Seeding;

/// <summary>
/// Gives the freshly seeded catalog a sellable balance so the storefront does not show every new
/// product as «ناموجود». Stock is booked as an opening adjustment on the main warehouse.
/// </summary>
public static class InventoryStorefrontSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IReadOnlyDictionary<Guid, decimal> stockByProduct,
        CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<InventoryDbContext>();
        var productIds = stockByProduct.Keys.Select(CatalogProductId.From).ToArray();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Holds and ledger rows that point at the replaced catalog would otherwise stay as orphans.
        await db.StockReservations.Where(hold => !productIds.Contains(hold.ProductId))
            .ExecuteDeleteAsync(cancellationToken);
        await db.StockLedgerEntries.Where(entry => !productIds.Contains(entry.ProductId))
            .ExecuteDeleteAsync(cancellationToken);

        var location = await db.StockLocations.OrderBy(item => item.Name).FirstOrDefaultAsync(cancellationToken);
        if (location is null)
        {
            location = StockLocation.Create("انبار اصلی", StockLocationKind.Warehouse, "انبار مرکزی فروشگاه");
            db.StockLocations.Add(location);
        }

        var now = DateTimeOffset.UtcNow;
        foreach (var (productId, quantity) in stockByProduct)
        {
            if (quantity <= 0) continue;
            db.StockLedgerEntries.Add(StockLedgerEntry.Record(
                CatalogProductId.From(productId),
                location.Id,
                quantity,
                StockMovementKind.Adjustment,
                now,
                "موجودی اولیهٔ کاتالوگ"));
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
