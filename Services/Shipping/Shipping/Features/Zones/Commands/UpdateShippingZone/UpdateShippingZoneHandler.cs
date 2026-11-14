using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.Zones;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.Zones.Commands.UpdateShippingZone;

internal static class UpdateShippingZoneHandler
{
    internal static async Task<IResult> HandleAsync(Guid id, ShippingZoneRequest request, IShippingDbContext db,
        CancellationToken cancellationToken)
    {
        var zone = await db.Set<ShippingZone>().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (zone is null) return Results.NotFound();

        var code = request.Code.Trim();
        if (await db.Query<ShippingZone>().AnyAsync(x => x.Id != id && x.Code == code, cancellationToken))
            return Results.Conflict(new { message = "A shipping zone with this code already exists." });

        zone.Update(request.Name, code, request.Province, request.City);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(zone.ToResponse());
    }
}
