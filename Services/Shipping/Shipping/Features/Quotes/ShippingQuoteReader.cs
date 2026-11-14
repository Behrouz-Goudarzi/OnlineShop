using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.DeliverySlots;
using OnlineShop.Services.Shipping.Domain.Methods;
using OnlineShop.Services.Shipping.Domain.Zones;
using OnlineShop.Services.Shipping.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Shipping.Features.Quotes;

internal sealed class ShippingQuoteReader(IShippingDbContext db) : IShippingQuoteReader
{
    public async Task<decimal?> GetFeeAsync(decimal subtotal, Guid zoneId, Guid methodId,
        Guid? deliverySlotId = null, CancellationToken cancellationToken = default)
    {
        if (subtotal < 0 || zoneId == Guid.Empty || methodId == Guid.Empty) return null;

        var zoneIsActive = await db.Query<ShippingZone>()
            .AnyAsync(x => x.Id == zoneId && x.Active, cancellationToken);
        if (!zoneIsActive) return null;

        var method = await db.Query<ShippingMethod>()
            .SingleOrDefaultAsync(x => x.Id == methodId && x.Active, cancellationToken);
        if (method is null) return null;

        if (deliverySlotId.HasValue
            && !await db.Query<DeliverySlot>().AnyAsync(
                x => x.Id == deliverySlotId.Value && x.Active, cancellationToken))
            return null;

        return method.CalculateFee(subtotal);
    }
}
