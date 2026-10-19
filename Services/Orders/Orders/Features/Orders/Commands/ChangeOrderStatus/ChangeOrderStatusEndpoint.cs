using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;
namespace OnlineShop.Services.Orders.Features.Orders.Commands.ChangeOrderStatus;
internal static class ChangeOrderStatusEndpoint
{
    internal static IEndpointRouteBuilder MapChangeOrderStatusEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("/api/orders/{orderId:guid}/status", ChangeOrderStatusHandler.HandleAsync).WithName("ChangeOrderStatus").RequireAuthorization("BackOffice").AddEndpointFilter<ValidationEndpointFilter<ChangeOrderStatusRequest>>(); return endpoints;
    }
}
