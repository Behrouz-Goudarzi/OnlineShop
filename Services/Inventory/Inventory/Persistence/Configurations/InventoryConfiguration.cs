using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Inventory.Domain.Locations;
using OnlineShop.Services.Inventory.Domain.Locations.Enumerations;
using OnlineShop.Services.Inventory.Domain.Purchasing;
using OnlineShop.Services.Inventory.Domain.Purchasing.Entities;
using OnlineShop.Services.Inventory.Domain.Purchasing.Enumerations;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Inventory.Domain.Shared.ValueObjects;
using OnlineShop.Services.Inventory.Domain.Stock;
using OnlineShop.Services.Inventory.Domain.Stock.Enumerations;
using OnlineShop.Services.Inventory.Domain.Outbox;
using OnlineShop.Services.Inventory.Domain.Transfers;
using OnlineShop.Services.Inventory.Domain.Suppliers;
using OnlineShop.Services.Inventory.Domain.Suppliers.Enumerations;

namespace OnlineShop.Services.Inventory.Persistence.Configurations;

internal sealed class StockLocationConfiguration : IEntityTypeConfiguration<StockLocation>
{
    public void Configure(EntityTypeBuilder<StockLocation> builder)
    {
        builder.ToTable("StockLocations", "Inventory"); builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new StockLocationId(x)).ValueGeneratedNever();
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired(); builder.Property(x => x.Address).HasMaxLength(1000);
        builder.Property(x => x.Kind).HasConversion(x => x.Id, x => Enumeration.FromValue<StockLocationKind>(x)).IsRequired();
    }
}
internal sealed class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.ToTable("Suppliers", "Inventory"); builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new SupplierId(x)).ValueGeneratedNever();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired(); builder.Property(x => x.Phone).HasMaxLength(64); builder.Property(x => x.Notes).HasMaxLength(2000);
        builder.Property(x => x.Kind).HasConversion(x => x.Id, x => Enumeration.FromValue<SupplierKind>(x)).IsRequired();
    }
}
internal sealed class PurchaseReceiptConfiguration : IEntityTypeConfiguration<PurchaseReceipt>
{
    public void Configure(EntityTypeBuilder<PurchaseReceipt> builder)
    {
        builder.ToTable("PurchaseReceipts", "Inventory"); builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new PurchaseReceiptId(x)).ValueGeneratedNever();
        builder.Property(x => x.SupplierId).HasConversion(x => x.Value, x => new SupplierId(x)).IsRequired();
        builder.Property(x => x.DestinationLocationId).HasConversion(x => x.Value, x => new StockLocationId(x)).IsRequired();
        builder.Property(x => x.InvoiceNumber).HasMaxLength(128).IsRequired(); builder.Property(x => x.PurchasedAt).IsRequired();
        builder.Property(x => x.Status).HasConversion(x => x.Id, x => Enumeration.FromValue<PurchaseReceiptStatus>(x)).IsRequired();
        builder.HasIndex(x => new { x.SupplierId, x.InvoiceNumber }).IsUnique();
        builder.HasMany(x => x.Lines).WithOne().HasForeignKey("PurchaseReceiptId").OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
internal sealed class PurchaseReceiptLineConfiguration : IEntityTypeConfiguration<PurchaseReceiptLine>
{
    public void Configure(EntityTypeBuilder<PurchaseReceiptLine> builder)
    {
        builder.ToTable("PurchaseReceiptLines", "Inventory"); builder.HasKey(x => x.Id); builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ProductId).HasConversion(x => x.Value, x => new CatalogProductId(x)).IsRequired();
        builder.OwnsOne(x => x.Quantity, value => value.Property(x => x.Value).HasColumnName("Quantity").HasPrecision(18, 4).IsRequired());
        builder.OwnsOne(x => x.UnitCost, value => { value.Property(x => x.Amount).HasColumnName("UnitCost").HasPrecision(18, 4).IsRequired(); value.Property(x => x.Currency).HasColumnName("Currency").HasMaxLength(3).IsRequired(); });
    }
}
internal sealed class StockLedgerEntryConfiguration : IEntityTypeConfiguration<StockLedgerEntry>
{
    public void Configure(EntityTypeBuilder<StockLedgerEntry> builder)
    {
        builder.ToTable("StockLedgerEntries", "Inventory"); builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new StockLedgerEntryId(x)).ValueGeneratedNever();
        builder.Property(x => x.ProductId).HasConversion(x => x.Value, x => new CatalogProductId(x)).IsRequired();
        builder.Property(x => x.LocationId).HasConversion(x => x.Value, x => new StockLocationId(x)).IsRequired();
        builder.Property(x => x.IsInbound).IsRequired();
        builder.Property(x => x.Kind).HasConversion(x => x.Id, x => Enumeration.FromValue<StockMovementKind>(x)).IsRequired();
        builder.OwnsOne(x => x.Quantity, value => value.Property(x => x.Value).HasColumnName("Quantity").HasPrecision(18, 4).IsRequired());
        builder.Property(x => x.Reference).HasMaxLength(200).IsRequired(); builder.HasIndex(x => new { x.ProductId, x.LocationId, x.OccurredAt });
    }
}

internal sealed class CancellationRestockReceiptConfiguration : IEntityTypeConfiguration<CancellationRestockReceipt>
{
    public void Configure(EntityTypeBuilder<CancellationRestockReceipt> builder)
    {
        builder.ToTable("CancellationRestockReceipts", "Inventory");
        builder.HasKey(x => x.OperationId);
        builder.Property(x => x.Fingerprint).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(500).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.OperationId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class CancellationRestockReceiptLineConfiguration : IEntityTypeConfiguration<CancellationRestockReceiptLine>
{
    public void Configure(EntityTypeBuilder<CancellationRestockReceiptLine> builder)
    {
        builder.ToTable("CancellationRestockReceiptLines", "Inventory");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ProductId).IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(18, 4).IsRequired();
        builder.HasIndex(x => new { x.OperationId, x.ProductId }).IsUnique();
    }
}

internal sealed class StocktakeConfiguration : IEntityTypeConfiguration<Stocktake>
{
    public void Configure(EntityTypeBuilder<Stocktake> builder)
    {
        builder.ToTable("Stocktakes", "Inventory"); builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new StocktakeId(x)).ValueGeneratedNever();
        builder.Property(x => x.LocationId).HasConversion(x => x.Value, x => new StockLocationId(x)).IsRequired();
        builder.Property(x => x.CountedAt).IsRequired(); builder.Property(x => x.Reference).HasMaxLength(200).IsRequired();
        builder.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.StocktakeId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex(x => new { x.LocationId, x.CountedAt });
    }
}

internal sealed class StocktakeLineConfiguration : IEntityTypeConfiguration<StocktakeLine>
{
    public void Configure(EntityTypeBuilder<StocktakeLine> builder)
    {
        builder.ToTable("StocktakeLines", "Inventory"); builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new StocktakeLineId(x)).ValueGeneratedNever();
        builder.Property(x => x.ProductId).HasConversion(x => x.Value, x => new CatalogProductId(x)).IsRequired();
        builder.Property(x => x.SystemQuantity).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.CountedQuantity).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.Difference).HasPrecision(18, 4).IsRequired();
        builder.HasIndex(x => new { x.StocktakeId, x.ProductId }).IsUnique();
    }
}

internal sealed class StockReservationConfiguration : IEntityTypeConfiguration<StockReservation>
{
    public void Configure(EntityTypeBuilder<StockReservation> builder)
    {
        builder.ToTable("StockReservations", "Inventory"); builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new StockReservationId(x)).ValueGeneratedNever();
        builder.Property(x => x.OrderId).IsRequired();
        builder.Property(x => x.ProductId).HasConversion(x => x.Value, x => new CatalogProductId(x)).IsRequired();
        builder.OwnsOne(x => x.Quantity, value => value.Property(x => x.Value).HasColumnName("Quantity").HasPrecision(18, 4).IsRequired());
        builder.Property(x => x.Status).HasConversion(x => x.Id, x => Enumeration.FromValue<ReservationStatus>(x)).IsRequired();
        builder.Property(x => x.ExpiresAt).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();
        // One hold per order line: a replayed order cannot reserve the same product twice.
        builder.HasIndex(x => new { x.OrderId, x.ProductId }).IsUnique();
        builder.HasIndex(x => new { x.ProductId, x.Status });
        builder.HasIndex(x => new { x.Status, x.ExpiresAt });
    }
}

internal sealed class StockTransferConfiguration : IEntityTypeConfiguration<StockTransfer>
{
    public void Configure(EntityTypeBuilder<StockTransfer> builder)
    {
        builder.ToTable("StockTransfers", "Inventory"); builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new StockTransferId(x)).ValueGeneratedNever();
        builder.Property(x => x.FromLocationId).HasConversion(x => x.Value, x => new StockLocationId(x)).IsRequired();
        builder.Property(x => x.ToLocationId).HasConversion(x => x.Value, x => new StockLocationId(x)).IsRequired();
        builder.Property(x => x.Note).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.Status).HasConversion<int>().IsRequired();
        builder.HasMany(x => x.Lines).WithOne().HasForeignKey("StockTransferId").OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex(x => new { x.Status, x.RequestedAt });
    }
}

internal sealed class StockTransferLineConfiguration : IEntityTypeConfiguration<StockTransferLine>
{
    public void Configure(EntityTypeBuilder<StockTransferLine> builder)
    {
        builder.ToTable("StockTransferLines", "Inventory"); builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new StockTransferLineId(x)).ValueGeneratedNever();
        builder.Property(x => x.ProductId).HasConversion(x => x.Value, x => new CatalogProductId(x)).IsRequired();
        builder.OwnsOne(x => x.RequestedQuantity, value => value.Property(x => x.Value).HasColumnName("RequestedQuantity").HasPrecision(18, 4).IsRequired());
        builder.Property(x => x.ReceivedQuantity).HasPrecision(18, 4).IsRequired();
        builder.HasIndex(x => x.ProductId);
    }
}

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("OutboxMessages", "Inventory"); builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new OutboxMessageId(x)).ValueGeneratedNever();
        builder.Property(x => x.Type).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Payload).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.LastError).HasMaxLength(1000);
        builder.HasIndex(x => new { x.ProcessedAt, x.OccurredAt });
    }
}

internal sealed class BackInStockSubscriptionConfiguration : IEntityTypeConfiguration<BackInStockSubscription>
{
    public void Configure(EntityTypeBuilder<BackInStockSubscription> builder)
    {
        builder.ToTable("BackInStockSubscriptions", "Inventory"); builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new BackInStockSubscriptionId(x)).ValueGeneratedNever();
        builder.Property(x => x.ProductId).HasConversion(x => x.Value, x => new CatalogProductId(x)).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(320).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();
        // One waiting row per person and product: a repeated click must not queue twice.
        builder.HasIndex(x => new { x.ProductId, x.Email }).IsUnique();
        builder.HasIndex(x => new { x.NotifiedAt, x.ProductId });
    }
}
