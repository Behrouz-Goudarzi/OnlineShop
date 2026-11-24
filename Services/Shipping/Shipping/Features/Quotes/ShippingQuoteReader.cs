using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.DeliverySlots;
using OnlineShop.Services.Shipping.Domain.Methods;
using OnlineShop.Services.Shipping.Domain.Zones;
using OnlineShop.Services.Shipping.Features;
using OnlineShop.Services.Shipping.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Shipping.Features.Quotes;

internal sealed class ShippingQuoteReader(IShippingDbContext db) : IShippingQuoteReader
{
    public async Task<decimal?> GetFeeAsync(decimal subtotal, Guid zoneId, Guid methodId,
        Guid? deliverySlotId = null, CancellationToken cancellationToken = default)
    {
        if (subtotal < 0 || zoneId == Guid.Empty || methodId == Guid.Empty) return null;

        // The zone must exist, be active and actually serve this method.
        if (!await ShippingLookups.ZoneServesMethodAsync(db, zoneId, methodId, cancellationToken)) return null;

        var method = await db.Query<ShippingMethod>()
            .SingleAsync(x => x.Id == methodId, cancellationToken);

        if (deliverySlotId.HasValue)
        {
            var slot = await db.Query<DeliverySlot>()
                .SingleOrDefaultAsync(x => x.Id == deliverySlotId.Value && x.Active, cancellationToken);
            if (slot is null || !slot.AppliesTo(zoneId, methodId)) return null;
        }

        return method.CalculateFee(subtotal);
    }
}
