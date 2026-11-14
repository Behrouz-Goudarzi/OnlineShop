using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.DeliverySlots;
using OnlineShop.Services.Shipping.Domain.Methods;
using OnlineShop.Services.Shipping.Domain.Zones;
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

        var slots = await db.Query<DeliverySlot>().Where(x => x.Active).OrderBy(x => x.StartTime)
            .Select(DeliverySlotMappings.Selector)
            .ToListAsync(cancellationToken);
        return Results.Ok(slots);
    }

    internal static Task<List<DeliverySlotResponse>> HandleAdminAsync(IShippingDbContext db,
        CancellationToken cancellationToken) =>
        db.Query<DeliverySlot>().OrderBy(x => x.Name).Select(DeliverySlotMappings.Selector)
            .ToListAsync(cancellationToken);
}
