using Microsoft.EntityFrameworkCore;
using OnlineShop.Shared.Contracts;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features;

internal sealed class ShippingQuoteReader(IShippingDbContext db) : IShippingQuoteReader
{
    public async Task<decimal?> GetFeeAsync(decimal subtotal, Guid zoneId, Guid methodId, Guid? deliverySlotId = null,
        CancellationToken cancellationToken = default)
    {
        if (subtotal < 0 || zoneId == Guid.Empty || methodId == Guid.Empty) return null;

        var zoneIsActive = await db.Zones.AsNoTracking().AnyAsync(x => x.Id == zoneId && x.Active, cancellationToken);
        if (!zoneIsActive) return null;

        var method = await db.Methods.AsNoTracking()
            .Where(x => x.Id == methodId && x.Active)
            .Select(x => new { x.BaseFee, x.FreeOverAmount })
            .SingleOrDefaultAsync(cancellationToken);
        if (method is null) return null;

        if (deliverySlotId.HasValue
            && !await db.Slots.AsNoTracking().AnyAsync(x => x.Id == deliverySlotId.Value && x.Active, cancellationToken))
            return null;

        return method.FreeOverAmount.HasValue && subtotal >= method.FreeOverAmount.Value ? 0 : method.BaseFee;
    }
}
