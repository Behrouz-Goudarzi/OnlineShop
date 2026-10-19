using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;
namespace OnlineShop.Services.Orders.Features.Orders.Commands.CreateOrder;
internal static class CreateOrderEndpoint
{
    internal static IEndpointRouteBuilder MapCreateOrderEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/orders", CreateOrderHandler.HandleAsync).WithName("CreateOrder").RequireAuthorization("CustomerOrBackOffice").AddEndpointFilter<ValidationEndpointFilter<CreateOrderRequest>>(); return endpoints;
    }
}
