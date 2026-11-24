using Microsoft.AspNetCore.Http;
using OnlineShop.Services.Shipping.Domain.DeliverySlots;
using OnlineShop.Services.Shipping.Features;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.DeliverySlots.Commands.CreateDeliverySlot;

internal static class CreateDeliverySlotHandler
{
    internal static async Task<IResult> HandleAsync(DeliverySlotRequest request, IShippingDbContext db,
        CancellationToken cancellationToken)
    {
        var scopeError = await ShippingLookups.ValidateSlotScopeAsync(db, request.ZoneId, request.MethodId,
            cancellationToken);
        if (scopeError is not null) return Results.BadRequest(new { message = scopeError });

        var slot = DeliverySlot.Create(request.Name, request.DayOfWeek, request.StartTime, request.EndTime,
            request.Capacity, request.ZoneId, request.MethodId);
        db.Set<DeliverySlot>().Add(slot);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/admin/shipping/slots/{slot.Id}", slot.ToResponse());
    }
}
