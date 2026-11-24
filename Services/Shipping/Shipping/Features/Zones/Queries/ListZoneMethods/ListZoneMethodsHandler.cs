using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.Methods;
using OnlineShop.Services.Shipping.Domain.Zones;
using OnlineShop.Services.Shipping.Features.Methods;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.Zones.Queries.ListZoneMethods;

internal static class ListZoneMethodsHandler
{
    /// <summary>Active methods a zone serves, ordered the way the storefront should present them.</summary>
    internal static async Task<IResult> HandlePublicAsync(Guid zoneId, IShippingDbContext db,
        CancellationToken cancellationToken)
    {
        if (!await db.Query<ShippingZone>().AnyAsync(x => x.Id == zoneId && x.Active, cancellationToken))
            return Results.NotFound();

        var methods = await db.Query<ShippingZoneMethod>()
            .Where(link => link.ZoneId == zoneId)
            .Join(db.Query<ShippingMethod>(), link => link.MethodId, method => method.Id, (_, method) => method)
            .Where(method => method.Active)
            .OrderBy(method => method.SortOrder).ThenBy(method => method.Name)
            .Select(ShippingMethodMappings.Selector)
            .ToListAsync(cancellationToken);
        return Results.Ok(methods);
    }

    /// <summary>Every method id linked to the zone, including inactive ones, for the admin editor.</summary>
    internal static Task<List<Guid>> HandleAdminAsync(Guid zoneId, IShippingDbContext db,
        CancellationToken cancellationToken) =>
        db.Query<ShippingZoneMethod>().Where(x => x.ZoneId == zoneId).Select(x => x.MethodId)
            .ToListAsync(cancellationToken);
}
