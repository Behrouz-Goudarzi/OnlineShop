using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace OnlineShop.Services.Shipping.Features.DeliverySlots.Commands.DeleteDeliverySlot;

internal static class DeleteDeliverySlotEndpoint
{
    internal static IEndpointRouteBuilder MapDeleteDeliverySlotEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapDelete("/api/admin/shipping/slots/{id:guid}", DeleteDeliverySlotHandler.HandleAsync)
            .RequireAuthorization("BackOffice");
        return endpoints;
    }
}
