using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.DeliverySlots;
using OnlineShop.Services.Shipping.Domain.Methods;
using OnlineShop.Services.Shipping.Domain.Zones;
using OnlineShop.Services.Shipping.Features;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.DeliverySlots.Queries.ListDeliverySlots;

internal static class ListDeliverySlotsHandler
{
    internal static async Task<IResult> HandlePublicAsync(Guid? zoneId, Guid? methodId, IShippingDbContext db,
        CancellationToken cancellationToken)
    {
        if (zoneId.HasValue
            && !await db.Query<ShippingZone>().AnyAsync(x => x.Id == zoneId.Value && x.Active, cancellationToken))
            return Results.NotFound();
        if (methodId.HasValue
            && !await db.Query<ShippingMethod>().AnyAsync(x => x.Id == methodId.Value && x.Active, cancellationToken))
            return Results.NotFound();
        // A method the zone does not serve has no delivery windows at all.
        if (zoneId.HasValue && methodId.HasValue
            && !await ShippingLookups.ZoneServesMethodAsync(db, zoneId.Value, methodId.Value, cancellationToken))
            return Results.Ok(Array.Empty<DeliverySlotResponse>());

        var query = db.Query<DeliverySlot>().Where(x => x.Active);
        if (zoneId.HasValue) query = query.Where(x => x.ZoneId == null || x.ZoneId == zoneId.Value);
        if (methodId.HasValue) query = query.Where(x => x.MethodId == null || x.MethodId == methodId.Value);

        var slots = await query.OrderBy(x => x.StartTime)
            .Select(DeliverySlotMappings.Selector)
            .ToListAsync(cancellationToken);
        return Results.Ok(slots);
    }

    internal static Task<List<DeliverySlotResponse>> HandleAdminAsync(IShippingDbContext db,
        CancellationToken cancellationToken) =>
        db.Query<DeliverySlot>().OrderBy(x => x.Name).Select(DeliverySlotMappings.Selector)
            .ToListAsync(cancellationToken);
}
