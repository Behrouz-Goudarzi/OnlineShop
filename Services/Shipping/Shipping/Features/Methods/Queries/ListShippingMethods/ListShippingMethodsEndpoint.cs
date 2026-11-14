using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.Methods.Queries.ListShippingMethods;

internal static class ListShippingMethodsEndpoint
{
    internal static IEndpointRouteBuilder MapListShippingMethodsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/shipping/methods",
                (IShippingDbContext db, CancellationToken ct) => ListShippingMethodsHandler.HandleAsync(db, false, ct))
            .AllowAnonymous();
        endpoints.MapGet("/api/admin/shipping/methods",
                (IShippingDbContext db, CancellationToken ct) => ListShippingMethodsHandler.HandleAsync(db, true, ct))
            .RequireAuthorization("BackOffice");
        return endpoints;
    }
}
