using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.Zones;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.Zones.Commands.CreateShippingZone;

internal static class CreateShippingZoneHandler
{
    internal static async Task<IResult> HandleAsync(ShippingZoneRequest request, IShippingDbContext db,
        CancellationToken cancellationToken)
    {
        var code = request.Code.Trim();
        if (await db.Query<ShippingZone>().AnyAsync(x => x.Code == code, cancellationToken))
            return Results.Conflict(new { message = "A shipping zone with this code already exists." });

        var zone = ShippingZone.Create(request.Name, code, request.Province, request.City);
        db.Set<ShippingZone>().Add(zone);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/admin/shipping/zones/{zone.Id}", zone.ToResponse());
    }
}
