using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
namespace OnlineShop.Services.Orders.Features.Orders.Queries.GetOrders;
internal static class GetOrdersEndpoint
{
    internal static IEndpointRouteBuilder MapGetOrdersEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/orders", async (IOrdersDbContext db, System.Security.Claims.ClaimsPrincipal principal, CancellationToken ct) => Results.Ok(await GetOrdersHandler.HandleAsync(db, principal, ct))).RequireAuthorization("CustomerOrBackOffice"); return endpoints;
    }
}
