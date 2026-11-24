using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.DeliverySlots;
using OnlineShop.Services.Shipping.Features;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.DeliverySlots.Commands.UpdateDeliverySlot;

internal static class UpdateDeliverySlotHandler
{
    internal static async Task<IResult> HandleAsync(Guid id, DeliverySlotRequest request, IShippingDbContext db,
        CancellationToken cancellationToken)
    {
        var slot = await db.Set<DeliverySlot>().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (slot is null) return Results.NotFound();

        var scopeError = await ShippingLookups.ValidateSlotScopeAsync(db, request.ZoneId, request.MethodId,
            cancellationToken);
        if (scopeError is not null) return Results.BadRequest(new { message = scopeError });

        slot.Update(request.Name, request.DayOfWeek, request.StartTime, request.EndTime, request.Capacity,
            request.ZoneId, request.MethodId);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(slot.ToResponse());
    }
}
