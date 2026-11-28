using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Shipping.Features.DeliverySlots.Commands.ChangeDeliverySlotStatus;
using OnlineShop.Services.Shipping.Features.DeliverySlots.Commands.CreateDeliverySlot;
using OnlineShop.Services.Shipping.Features.DeliverySlots.Commands.DeleteDeliverySlot;
using OnlineShop.Services.Shipping.Features.DeliverySlots.Commands.UpdateDeliverySlot;
using OnlineShop.Services.Shipping.Features.DeliverySlots.Queries.ListDeliverySlots;
using OnlineShop.Services.Shipping.Features.Methods.Commands.ChangeShippingMethodStatus;
using OnlineShop.Services.Shipping.Features.Methods.Commands.CreateShippingMethod;
using OnlineShop.Services.Shipping.Features.Methods.Commands.DeleteShippingMethod;
using OnlineShop.Services.Shipping.Features.Methods.Commands.UpdateShippingMethod;
using OnlineShop.Services.Shipping.Features.Methods.Queries.ListShippingMethods;
using OnlineShop.Services.Shipping.Features.Options;
using OnlineShop.Services.Shipping.Features.Quotes.Queries.GetShippingQuote;
using OnlineShop.Services.Shipping.Features.Zones.Commands.ChangeShippingZoneStatus;
using OnlineShop.Services.Shipping.Features.Zones.Commands.CreateShippingZone;
using OnlineShop.Services.Shipping.Features.Zones.Commands.DeleteShippingZone;
using OnlineShop.Services.Shipping.Features.Zones.Commands.SetZoneMethods;
using OnlineShop.Services.Shipping.Features.Zones.Commands.UpdateShippingZone;
using OnlineShop.Services.Shipping.Features.Zones.Queries.ListShippingZones;
using OnlineShop.Services.Shipping.Features.Zones.Queries.ListZoneMethods;

namespace OnlineShop.Services.Shipping.Features;

internal static class ShippingEndpointRegistration
{
    internal static IEndpointRouteBuilder MapShippingCommandEndpoints(this IEndpointRouteBuilder endpoints) =>
        endpoints
            .MapCreateShippingMethodEndpoint()
            .MapUpdateShippingMethodEndpoint()
            .MapChangeShippingMethodStatusEndpoints()
            .MapDeleteShippingMethodEndpoint()
            .MapCreateShippingZoneEndpoint()
            .MapUpdateShippingZoneEndpoint()
            .MapChangeShippingZoneStatusEndpoints()
            .MapDeleteShippingZoneEndpoint()
            .MapSetZoneMethodsEndpoint()
            .MapCreateDeliverySlotEndpoint()
            .MapUpdateDeliverySlotEndpoint()
            .MapChangeDeliverySlotStatusEndpoints()
            .MapDeleteDeliverySlotEndpoint();

    internal static IEndpointRouteBuilder MapShippingQueryEndpoints(this IEndpointRouteBuilder endpoints) =>
        endpoints
            .MapListShippingMethodsEndpoints()
            .MapListShippingZonesEndpoints()
            .MapListZoneMethodsEndpoints()
            .MapListDeliverySlotsEndpoints()
            .MapGetShippingQuoteEndpoint()
            .MapShippingOptionsEndpoint();
}
