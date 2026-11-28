using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;

namespace OnlineShop.Services.Orders.Features.Orders.Fulfilment;

internal sealed record SlaQueueRow(Guid Id, string CustomerName, string Status, string StatusTitle,
    DateTimeOffset StatusChangedAt, int AgeHours, decimal Total);

internal sealed record SlaQueueResponse(int SlaHours, int Count, IReadOnlyList<SlaQueueRow> Items);

/// <summary>
/// §6 SLA queue: orders that have sat in a fulfilment status longer than <c>Orders:FulfilmentSlaHours</c>.
/// The age is measured from the last status change, so a re-ship after a failed delivery restarts it.
/// </summary>
internal static class FulfilmentSlaEndpoint
{
    internal static IEndpointRouteBuilder MapFulfilmentSlaEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/orders/sla", HandleAsync)
            .WithName("GetFulfilmentSlaQueue")
            .RequireAuthorization("BackOffice");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(IOrdersDbContext db, IOptions<OrdersOptions> options,
        CancellationToken cancellationToken)
    {
        var slaHours = Math.Max(1, options.Value.FulfilmentSlaHours);
        var pageSize = Math.Clamp(options.Value.SlaQueuePageSize, 1, 500);
        var cutoff = DateTimeOffset.UtcNow.AddHours(-slaHours);

        var rows = await db.Query<Order>()
            .Where(order => (order.Status == OrderStatus.Paid || order.Status == OrderStatus.Processing
                             || order.Status == OrderStatus.PartiallyShipped || order.Status == OrderStatus.DeliveryFailed)
                            && order.StatusChangedAt < cutoff)
            .OrderBy(order => order.StatusChangedAt)
            .Take(pageSize)
            .Select(order => new SlaQueueRow(order.Id.Value, order.CustomerName, order.Status.ToString(), string.Empty,
                order.StatusChangedAt, 0,
                order.Lines.Sum(line => decimal.Round(line.UnitPrice * line.Quantity, 0)
                                        - decimal.Round(decimal.Round(line.UnitPrice * line.Quantity, 0) * line.DiscountPercent / 100m, 0))
                - order.OrderDiscount + order.ShippingFee))
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var items = rows
            .Select(row => row with
            {
                StatusTitle = OrderStatusMachine.Label((OrderStatus)Enum.Parse<OrderStatus>(row.Status)),
                AgeHours = (int)Math.Floor((now - row.StatusChangedAt).TotalHours)
            })
            .ToArray();

        return Results.Ok(new SlaQueueResponse(slaHours, items.Length, items));
    }
}
