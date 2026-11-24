using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.Methods;
using OnlineShop.Services.Shipping.Domain.Zones;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features;

/// <summary>Shared lookups so every slice applies the zone/method rules the same way.</summary>
internal static class ShippingLookups
{
    /// <summary>True when the zone and method are active and the zone actually serves the method.</summary>
    internal static async Task<bool> ZoneServesMethodAsync(IShippingDbContext db, Guid zoneId, Guid methodId,
        CancellationToken cancellationToken) =>
        await db.Query<ShippingZone>().AnyAsync(x => x.Id == zoneId && x.Active, cancellationToken)
        && await db.Query<ShippingMethod>().AnyAsync(x => x.Id == methodId && x.Active, cancellationToken)
        && await db.Query<ShippingZoneMethod>()
            .AnyAsync(x => x.ZoneId == zoneId && x.MethodId == methodId, cancellationToken);

    /// <summary>Validates the optional zone/method pair a delivery slot is restricted to.</summary>
    internal static async Task<string?> ValidateSlotScopeAsync(IShippingDbContext db, Guid? zoneId, Guid? methodId,
        CancellationToken cancellationToken)
    {
        if (zoneId is null && methodId is null) return null;
        if (zoneId is { } zone
            && !await db.Query<ShippingZone>().AnyAsync(x => x.Id == zone, cancellationToken))
            return "منطقهٔ ارسال انتخاب‌شده وجود ندارد.";
        if (methodId is { } method
            && !await db.Query<ShippingMethod>().AnyAsync(x => x.Id == method, cancellationToken))
            return "روش ارسال انتخاب‌شده وجود ندارد.";
        if (zoneId is { } scopedZone && methodId is { } scopedMethod
            && !await db.Query<ShippingZoneMethod>()
                .AnyAsync(x => x.ZoneId == scopedZone && x.MethodId == scopedMethod, cancellationToken))
            return "این روش ارسال برای منطقهٔ انتخاب‌شده تعریف نشده است.";
        return null;
    }
}
