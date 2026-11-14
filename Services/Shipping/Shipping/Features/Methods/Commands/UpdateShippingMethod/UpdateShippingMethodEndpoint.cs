using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Shipping.Features.Methods.Commands.UpdateShippingMethod;

internal static class UpdateShippingMethodEndpoint
{
    internal static IEndpointRouteBuilder MapUpdateShippingMethodEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("/api/admin/shipping/methods/{id:guid}", UpdateShippingMethodHandler.HandleAsync)
            .RequireAuthorization("BackOffice")
            .AddEndpointFilter<ValidationEndpointFilter<ShippingMethodRequest>>();
        return endpoints;
    }
}
