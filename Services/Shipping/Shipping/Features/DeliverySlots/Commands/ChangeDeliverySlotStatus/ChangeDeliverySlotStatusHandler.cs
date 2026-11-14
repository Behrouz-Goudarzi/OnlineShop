using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.DeliverySlots;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.DeliverySlots.Commands.ChangeDeliverySlotStatus;

internal static class ChangeDeliverySlotStatusHandler
{
    internal static async Task<IResult> HandleAsync(Guid id, bool activate, IShippingDbContext db,
        CancellationToken cancellationToken)
    {
        var slot = await db.Set<DeliverySlot>().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (slot is null) return Results.NotFound();

        if (activate) slot.Activate();
        else slot.Deactivate();
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(slot.ToResponse());
    }
}
