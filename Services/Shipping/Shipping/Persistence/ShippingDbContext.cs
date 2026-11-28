using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.DeliverySlots;
using OnlineShop.Services.Shipping.Domain.Methods;
using OnlineShop.Services.Shipping.Domain.Zones;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Shipping.Persistence;

internal sealed class ShippingDbContext(DbContextOptions<ShippingDbContext> options) : EfDbContext(options), IShippingDbContext
{
    internal DbSet<ShippingMethod> Methods => Set<ShippingMethod>();
    internal DbSet<ShippingZone> Zones => Set<ShippingZone>();
    internal DbSet<DeliverySlot> Slots => Set<DeliverySlot>();
    internal DbSet<DeliverySlotLoad> SlotLoads => Set<DeliverySlotLoad>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ShippingDbContext).Assembly);
}
