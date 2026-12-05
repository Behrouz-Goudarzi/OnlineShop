using Microsoft.EntityFrameworkCore;
using OnlineShop.Shared.Seedwork.Database;
using OnlineShop.Services.Inventory.Domain.Locations;
using OnlineShop.Services.Inventory.Domain.Suppliers;
using OnlineShop.Services.Inventory.Domain.Purchasing;
using OnlineShop.Services.Inventory.Domain.Purchasing.Entities;
using OnlineShop.Services.Inventory.Domain.Stock;
using OnlineShop.Services.Inventory.Domain.Outbox;
using OnlineShop.Services.Inventory.Domain.Transfers;

namespace OnlineShop.Services.Inventory.Persistence;

/// <summary>Inventory persistence boundary. Owned value objects (Money, InventoryQuantity) have no DbSet by EF rules.</summary>
public sealed class InventoryDbContext(DbContextOptions<InventoryDbContext> options) : EfDbContext(options), IInventoryDbContext
{
    internal DbSet<StockLocation> StockLocations => Set<StockLocation>();
    internal DbSet<Supplier> Suppliers => Set<Supplier>();
    internal DbSet<PurchaseReceipt> PurchaseReceipts => Set<PurchaseReceipt>();
    internal DbSet<PurchaseReceiptLine> PurchaseReceiptLines => Set<PurchaseReceiptLine>();
    internal DbSet<StockLedgerEntry> StockLedgerEntries => Set<StockLedgerEntry>();
    internal DbSet<CancellationRestockReceipt> CancellationRestockReceipts => Set<CancellationRestockReceipt>();
    internal DbSet<Stocktake> Stocktakes => Set<Stocktake>();
    internal DbSet<StocktakeLine> StocktakeLines => Set<StocktakeLine>();
    internal DbSet<StockReservation> StockReservations => Set<StockReservation>();
    internal DbSet<StockTransfer> StockTransfers => Set<StockTransfer>();
    internal DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    internal DbSet<BackInStockSubscription> BackInStockSubscriptions => Set<BackInStockSubscription>();
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(InventoryDbContext).Assembly);
}
