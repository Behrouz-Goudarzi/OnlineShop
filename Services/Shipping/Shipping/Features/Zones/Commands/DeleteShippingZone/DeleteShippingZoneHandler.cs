using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.Zones;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.Zones.Commands.DeleteShippingZone;

internal static class DeleteShippingZoneHandler
{
    internal static async Task<IResult> HandleAsync(Guid id, IShippingDbContext db, CancellationToken cancellationToken)
    {
        var zone = await db.Set<ShippingZone>().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (zone is null) return Results.NotFound();

        db.Set<ShippingZone>().Remove(zone);
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }
}
