using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Shipping.Features.Zones.Commands.UpdateShippingZone;

internal static class UpdateShippingZoneEndpoint
{
    internal static IEndpointRouteBuilder MapUpdateShippingZoneEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("/api/admin/shipping/zones/{id:guid}", UpdateShippingZoneHandler.HandleAsync)
            .RequireAuthorization("BackOffice")
            .AddEndpointFilter<ValidationEndpointFilter<ShippingZoneRequest>>();
        return endpoints;
    }
}
