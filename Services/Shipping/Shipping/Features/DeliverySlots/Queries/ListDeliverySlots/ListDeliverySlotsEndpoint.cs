using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.DeliverySlots.Queries.ListDeliverySlots;

internal static class ListDeliverySlotsEndpoint
{
    internal static IEndpointRouteBuilder MapListDeliverySlotsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/shipping/slots",
                (Guid? zoneId, Guid? methodId, IShippingDbContext db, CancellationToken ct) =>
                    ListDeliverySlotsHandler.HandlePublicAsync(zoneId, methodId, db, ct))
            .AllowAnonymous();
        endpoints.MapGet("/api/admin/shipping/slots",
                (IShippingDbContext db, CancellationToken ct) =>
                    ListDeliverySlotsHandler.HandleAdminAsync(db, ct))
            .RequireAuthorization("BackOffice");
        return endpoints;
    }
}
