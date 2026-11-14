using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.DeliverySlots;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.DeliverySlots.Commands.DeleteDeliverySlot;

internal static class DeleteDeliverySlotHandler
{
    internal static async Task<IResult> HandleAsync(Guid id, IShippingDbContext db, CancellationToken cancellationToken)
    {
        var slot = await db.Set<DeliverySlot>().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (slot is null) return Results.NotFound();

        db.Set<DeliverySlot>().Remove(slot);
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }
}
