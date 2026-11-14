using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Shipping.Features.Zones.Commands.CreateShippingZone;

internal static class CreateShippingZoneEndpoint
{
    internal static IEndpointRouteBuilder MapCreateShippingZoneEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/admin/shipping/zones", CreateShippingZoneHandler.HandleAsync)
            .RequireAuthorization("BackOffice")
            .AddEndpointFilter<ValidationEndpointFilter<ShippingZoneRequest>>();
        return endpoints;
    }
}
