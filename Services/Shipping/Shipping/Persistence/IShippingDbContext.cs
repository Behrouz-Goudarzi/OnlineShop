using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain;

namespace OnlineShop.Services.Shipping.Persistence;

public interface IShippingDbContext
{
    DbSet<ShippingMethod> Methods { get; }
    DbSet<ShippingZone> Zones { get; }
    DbSet<DeliverySlot> Slots { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
