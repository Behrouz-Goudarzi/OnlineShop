using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain;

namespace OnlineShop.Services.Shipping.Persistence;

public sealed class ShippingDbContext(DbContextOptions<ShippingDbContext> options) : DbContext(options), IShippingDbContext
{
    public DbSet<ShippingMethod> Methods => Set<ShippingMethod>();
    public DbSet<ShippingZone> Zones => Set<ShippingZone>();
    public DbSet<DeliverySlot> Slots => Set<DeliverySlot>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ShippingMethod>(b => { b.ToTable("ShippingMethods", "Shipping"); b.HasKey(x => x.Id); b.Property(x => x.Name).HasMaxLength(120).IsRequired(); b.Property(x => x.Code).HasMaxLength(50).IsRequired(); b.Property(x => x.Description).HasMaxLength(1000); b.Property(x => x.DeliveryType).HasConversion<int>(); b.Property(x => x.BaseFee).HasPrecision(18, 2); b.Property(x => x.FreeOverAmount).HasPrecision(18, 2); b.HasIndex(x => x.Code).IsUnique(); });
        modelBuilder.Entity<ShippingZone>(b => { b.ToTable("ShippingZones", "Shipping"); b.HasKey(x => x.Id); b.Property(x => x.Name).HasMaxLength(120).IsRequired(); b.Property(x => x.Code).HasMaxLength(50).IsRequired(); b.Property(x => x.Province).HasMaxLength(120); b.Property(x => x.City).HasMaxLength(120); b.HasIndex(x => x.Code).IsUnique(); });
        modelBuilder.Entity<DeliverySlot>(b => { b.ToTable("DeliverySlots", "Shipping"); b.HasKey(x => x.Id); b.Property(x => x.Name).HasMaxLength(120).IsRequired(); b.Property(x => x.StartTime).HasColumnType("time"); b.Property(x => x.EndTime).HasColumnType("time"); });
    }
}
