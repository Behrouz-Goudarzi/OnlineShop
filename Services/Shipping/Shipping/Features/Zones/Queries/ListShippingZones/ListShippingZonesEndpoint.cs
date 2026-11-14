using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.Zones.Queries.ListShippingZones;

internal static class ListShippingZonesEndpoint
{
    internal static IEndpointRouteBuilder MapListShippingZonesEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/shipping/zones",
                (IShippingDbContext db, CancellationToken ct) => ListShippingZonesHandler.HandleAsync(db, false, ct))
            .AllowAnonymous();
        endpoints.MapGet("/api/admin/shipping/zones",
                (IShippingDbContext db, CancellationToken ct) => ListShippingZonesHandler.HandleAsync(db, true, ct))
            .RequireAuthorization("BackOffice");
        return endpoints;
    }
}
