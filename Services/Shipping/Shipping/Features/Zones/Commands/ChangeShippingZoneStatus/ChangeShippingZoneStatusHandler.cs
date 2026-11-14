using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.Zones;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.Zones.Commands.ChangeShippingZoneStatus;

internal static class ChangeShippingZoneStatusHandler
{
    internal static async Task<IResult> HandleAsync(Guid id, bool activate, IShippingDbContext db,
        CancellationToken cancellationToken)
    {
        var zone = await db.Set<ShippingZone>().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (zone is null) return Results.NotFound();

        if (activate) zone.Activate();
        else zone.Deactivate();
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(zone.ToResponse());
    }
}
