using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.Zones.Queries.ListZoneMethods;

internal static class ListZoneMethodsEndpoint
{
    internal static IEndpointRouteBuilder MapListZoneMethodsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/shipping/zones/{zoneId:guid}/methods",
                (Guid zoneId, IShippingDbContext db, CancellationToken ct) =>
                    ListZoneMethodsHandler.HandlePublicAsync(zoneId, db, ct))
            .AllowAnonymous();
        endpoints.MapGet("/api/admin/shipping/zones/{zoneId:guid}/methods",
                (Guid zoneId, IShippingDbContext db, CancellationToken ct) =>
                    ListZoneMethodsHandler.HandleAdminAsync(zoneId, db, ct))
            .RequireAuthorization("BackOffice");
        return endpoints;
    }
}
