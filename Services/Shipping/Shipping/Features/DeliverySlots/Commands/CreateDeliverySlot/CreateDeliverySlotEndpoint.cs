using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Shipping.Features.DeliverySlots.Commands.CreateDeliverySlot;

internal static class CreateDeliverySlotEndpoint
{
    internal static IEndpointRouteBuilder MapCreateDeliverySlotEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/admin/shipping/slots", CreateDeliverySlotHandler.HandleAsync)
            .RequireAuthorization("BackOffice")
            .AddEndpointFilter<ValidationEndpointFilter<DeliverySlotRequest>>();
        return endpoints;
    }
}
