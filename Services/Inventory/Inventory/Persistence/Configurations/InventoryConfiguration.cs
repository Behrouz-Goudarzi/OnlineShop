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
