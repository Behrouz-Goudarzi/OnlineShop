using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Shipping.Features.Methods.Commands.CreateShippingMethod;

internal static class CreateShippingMethodEndpoint
{
    internal static IEndpointRouteBuilder MapCreateShippingMethodEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/admin/shipping/methods", CreateShippingMethodHandler.HandleAsync)
            .RequireAuthorization("BackOffice")
            .AddEndpointFilter<ValidationEndpointFilter<ShippingMethodRequest>>();
        return endpoints;
    }
}
