using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.DeliverySlots.Commands.ChangeDeliverySlotStatus;

internal static class ChangeDeliverySlotStatusEndpoint
{
    internal static IEndpointRouteBuilder MapChangeDeliverySlotStatusEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/admin/shipping/slots/{id:guid}/activate",
                (Guid id, IShippingDbContext db, CancellationToken ct) =>
                    ChangeDeliverySlotStatusHandler.HandleAsync(id, true, db, ct))
            .RequireAuthorization("BackOffice");
        endpoints.MapPost("/api/admin/shipping/slots/{id:guid}/deactivate",
                (Guid id, IShippingDbContext db, CancellationToken ct) =>
                    ChangeDeliverySlotStatusHandler.HandleAsync(id, false, db, ct))
            .RequireAuthorization("BackOffice");
        return endpoints;
    }
}
