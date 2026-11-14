using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Shipping.Persistence;

namespace OnlineShop.Services.Shipping.Features.Methods.Commands.ChangeShippingMethodStatus;

internal static class ChangeShippingMethodStatusEndpoint
{
    internal static IEndpointRouteBuilder MapChangeShippingMethodStatusEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/admin/shipping/methods/{id:guid}/activate",
                (Guid id, IShippingDbContext db, CancellationToken ct) =>
                    ChangeShippingMethodStatusHandler.HandleAsync(id, true, db, ct))
            .RequireAuthorization("BackOffice");
        endpoints.MapPost("/api/admin/shipping/methods/{id:guid}/deactivate",
                (Guid id, IShippingDbContext db, CancellationToken ct) =>
                    ChangeShippingMethodStatusHandler.HandleAsync(id, false, db, ct))
            .RequireAuthorization("BackOffice");
        return endpoints;
    }
}
