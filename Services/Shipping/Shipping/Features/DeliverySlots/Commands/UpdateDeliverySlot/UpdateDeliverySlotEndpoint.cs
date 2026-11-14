using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Shipping.Features.DeliverySlots.Commands.UpdateDeliverySlot;

internal static class UpdateDeliverySlotEndpoint
{
    internal static IEndpointRouteBuilder MapUpdateDeliverySlotEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("/api/admin/shipping/slots/{id:guid}", UpdateDeliverySlotHandler.HandleAsync)
            .RequireAuthorization("BackOffice")
            .AddEndpointFilter<ValidationEndpointFilter<DeliverySlotRequest>>();
        return endpoints;
    }
}
