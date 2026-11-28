using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Orders.Features.Orders.Commands.ChangeOrderStatus;
using OnlineShop.Services.Orders.Features.Orders.Commands.CreateOrder;
using OnlineShop.Services.Orders.Features.Orders.Fulfilment;
using OnlineShop.Services.Orders.Features.Orders.Queries.GetOrders;
using OnlineShop.Services.Orders.Features.Orders.Queries.GetOrder;

namespace OnlineShop.Services.Orders.Features;

internal static class OrdersEndpointRegistration
{
    internal static IEndpointRouteBuilder MapOrderCommandEndpoints(this IEndpointRouteBuilder endpoints) =>
        endpoints
            .MapCreateOrderEndpoint()
            .MapChangeOrderStatusEndpoint()
            .MapShipOrderEndpoint()
            .MapCancelOrderLinesEndpoint()
            .MapAddOrderNoteEndpoint()
            .MapReportDeliveryFailureEndpoint();

    internal static IEndpointRouteBuilder MapOrderQueryEndpoints(this IEndpointRouteBuilder endpoints) =>
        endpoints
            .MapGetOrdersEndpoint()
            .MapGetOrderEndpoint()
            .MapGetOrderTimelineEndpoint()
            .MapFulfilmentSlaEndpoint();
}
