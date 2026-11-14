using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.DeliverySlots;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.DeliverySlots.Commands.UpdateDeliverySlot;

internal static class UpdateDeliverySlotHandler
{
    internal static async Task<IResult> HandleAsync(Guid id, DeliverySlotRequest request, IShippingDbContext db,
        CancellationToken cancellationToken)
    {
        var slot = await db.Set<DeliverySlot>().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (slot is null) return Results.NotFound();

        slot.Update(request.Name, request.DayOfWeek, request.StartTime, request.EndTime, request.Capacity);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(slot.ToResponse());
    }
}
