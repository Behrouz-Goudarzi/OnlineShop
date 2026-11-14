using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.Zones;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.Zones.Queries.ListShippingZones;

internal static class ListShippingZonesHandler
{
    internal static Task<List<ShippingZoneResponse>> HandleAsync(IShippingDbContext db, bool includeInactive,
        CancellationToken cancellationToken)
    {
        var query = db.Query<ShippingZone>();
        if (!includeInactive) query = query.Where(x => x.Active);
        return query.OrderBy(x => x.Name)
            .Select(ShippingZoneMappings.Selector)
            .ToListAsync(cancellationToken);
    }
}
