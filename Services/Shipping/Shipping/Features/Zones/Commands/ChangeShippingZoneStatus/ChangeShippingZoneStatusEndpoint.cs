using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.Zones.Commands.ChangeShippingZoneStatus;

internal static class ChangeShippingZoneStatusEndpoint
{
    internal static IEndpointRouteBuilder MapChangeShippingZoneStatusEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/admin/shipping/zones/{id:guid}/activate",
                (Guid id, IShippingDbContext db, CancellationToken ct) =>
                    ChangeShippingZoneStatusHandler.HandleAsync(id, true, db, ct))
            .RequireAuthorization("BackOffice");
        endpoints.MapPost("/api/admin/shipping/zones/{id:guid}/deactivate",
                (Guid id, IShippingDbContext db, CancellationToken ct) =>
                    ChangeShippingZoneStatusHandler.HandleAsync(id, false, db, ct))
            .RequireAuthorization("BackOffice");
        return endpoints;
    }
}
