using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OnlineShop.Services.Orders.Features.Orders.Commands.ChangeOrderStatus;
using OnlineShop.Services.Orders.Features.Orders.Commands.CancelOrderLines;
using OnlineShop.Services.Orders.Features.Orders.Commands.CreateOrder;
using OnlineShop.Services.Orders.Features.Orders.Fulfilment;
using OnlineShop.Services.Orders.Features.Orders.Queries.GetOrders;
using OnlineShop.Services.Orders.Features.Orders.Queries.GetOrder;
using OnlineShop.Services.Orders.Features.Orders.Queries.GetCancellationReceipt;

using OnlineShop.Services.Orders.Features.Checkout;
using OnlineShop.Services.Orders.Features.Reports;

namespace OnlineShop.Services.Orders.Features;

internal static class OrdersEndpointRegistration
{
    internal static IEndpointRouteBuilder MapOrderCommandEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints
            .MapCreateOrderEndpoint()
            .MapCheckoutEndpoints()
            .MapChangeOrderStatusEndpoint()
            .MapShipOrderEndpoint()
            .MapCancelOrderLinesEndpoint()
            .MapAddOrderNoteEndpoint()
            .MapReportDeliveryFailureEndpoint();

        var options = endpoints.ServiceProvider.GetRequiredService<IOptions<OrdersOptions>>().Value;
        if (options.EnableIdempotentPartialCancellationEndpoint)
            endpoints.MapIdempotentCancelOrderLinesEndpoint();

        return endpoints;
    }

    internal static IEndpointRouteBuilder MapOrderQueryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints
            .MapGetOrdersEndpoint()
            .MapGetOrderEndpoint()
            .MapGetOrderTimelineEndpoint()
            .MapFulfilmentSlaEndpoint()
            .MapReportsEndpoints();

        var options = endpoints.ServiceProvider.GetRequiredService<IOptions<OrdersOptions>>().Value;
        if (options.EnableCancellationReceiptQueryEndpoint)
            endpoints.MapCancellationReceiptQueryEndpoint();

        return endpoints;
    }
}
