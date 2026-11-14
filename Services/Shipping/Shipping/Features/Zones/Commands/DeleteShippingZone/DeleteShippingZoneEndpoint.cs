using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace OnlineShop.Services.Shipping.Features.Zones.Commands.DeleteShippingZone;

internal static class DeleteShippingZoneEndpoint
{
    internal static IEndpointRouteBuilder MapDeleteShippingZoneEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapDelete("/api/admin/shipping/zones/{id:guid}", DeleteShippingZoneHandler.HandleAsync)
            .RequireAuthorization("BackOffice");
        return endpoints;
    }
}
