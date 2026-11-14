using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace OnlineShop.Services.Shipping.Features.Methods.Commands.DeleteShippingMethod;

internal static class DeleteShippingMethodEndpoint
{
    internal static IEndpointRouteBuilder MapDeleteShippingMethodEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapDelete("/api/admin/shipping/methods/{id:guid}", DeleteShippingMethodHandler.HandleAsync)
            .RequireAuthorization("BackOffice");
        return endpoints;
    }
}
