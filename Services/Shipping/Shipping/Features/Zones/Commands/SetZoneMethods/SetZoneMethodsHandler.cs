using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.Methods;
using OnlineShop.Services.Shipping.Domain.Zones;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.Zones.Commands.SetZoneMethods;

/// <summary>Replaces the set of shipping methods a zone serves.</summary>
internal static class SetZoneMethodsHandler
{
    internal static async Task<IResult> HandleAsync(Guid zoneId, SetZoneMethodsRequest request, IShippingDbContext db,
        CancellationToken cancellationToken)
    {
        if (!await db.Query<ShippingZone>().AnyAsync(x => x.Id == zoneId, cancellationToken))
            return Results.NotFound();

        var requested = (request.MethodIds ?? []).Where(x => x != Guid.Empty).Distinct().ToArray();
        if (requested.Length > 0)
        {
            var known = await db.Query<ShippingMethod>().Where(x => requested.Contains(x.Id))
                .Select(x => x.Id).ToListAsync(cancellationToken);
            if (known.Count != requested.Length)
                return Results.BadRequest(new { message = "برخی از روش‌های ارسال انتخاب‌شده وجود ندارند." });
        }

        var links = db.Set<ShippingZoneMethod>();
        var current = await links.Where(x => x.ZoneId == zoneId).ToListAsync(cancellationToken);
        links.RemoveRange(current);
        links.AddRange(requested.Select(methodId => new ShippingZoneMethod(zoneId, methodId)));
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(requested);
    }
}
