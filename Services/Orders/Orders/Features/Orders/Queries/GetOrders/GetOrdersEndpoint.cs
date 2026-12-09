using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
namespace OnlineShop.Services.Orders.Features.Orders.Queries.GetOrders;
internal static class GetOrdersEndpoint
{
    internal static IEndpointRouteBuilder MapGetOrdersEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/orders", async (IOrdersDbContext db, System.Security.Claims.ClaimsPrincipal principal, int page = 1, int pageSize = 20, string? q = null, CancellationToken ct = default) => Results.Ok(await GetOrdersHandler.HandleAsync(db, principal, page, pageSize, q, ct))).RequireAuthorization("CustomerOrBackOffice"); return endpoints;
    }
}
