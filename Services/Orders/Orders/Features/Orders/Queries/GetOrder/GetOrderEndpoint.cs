using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Features.Orders;
using System.Security.Claims;

namespace OnlineShop.Services.Orders.Features.Orders.Queries.GetOrder;

/// <summary>
/// The customer's own order, with its lines. The returns flow needs the lines and the delivered
/// timestamp, and the order tracking page needs the status; both read the same projection.
///
/// The lookup filters by the caller's id unless the caller is back office, so an order id alone is
/// never enough to read someone else's order (IDOR).
/// </summary>
internal static class GetOrderEndpoint
{
    internal static IEndpointRouteBuilder MapGetOrderEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/orders/{orderId:guid}", HandleAsync)
            .RequireAuthorization("CustomerOrBackOffice");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(Guid orderId, IOrdersDbContext db, ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var isBackOffice = principal.IsInRole("BackOffice") || principal.IsInRole("Admin");
        Guid? customerId = Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var parsed)
            ? parsed
            : null;

        var query = db.Query<Order>().Where(order => order.Id == new Domain.Orders.StronglyTypeds.OrderId(orderId));
        if (!isBackOffice)
        {
            if (customerId is null) return Results.Forbid();
            query = query.Where(order => order.CustomerId == customerId);
        }

        var summary = await query.SelectSummary().FirstOrDefaultAsync(cancellationToken);
        if (summary is null) return Results.NotFound();

        var lines = await db.Query<Order>()
            .Where(order => order.Id == new Domain.Orders.StronglyTypeds.OrderId(orderId))
            .SelectMany(order => order.Lines.Select(line => new OrderLineResponse(
                line.Id.Value,
                line.ProductId.Value,
                line.ProductName,
                line.UnitPrice,
                line.Quantity,
                line.DiscountPercent,
                decimal.Round(line.UnitPrice * line.Quantity, 0)
                    - decimal.Round(decimal.Round(line.UnitPrice * line.Quantity, 0) * line.DiscountPercent / 100m, 0),
                line.NonReturnable,
                line.ShippedQuantity,
                line.CanceledQuantity)))
            .ToListAsync(cancellationToken);

        var deliveredAt = await db.Query<Order>()
            .Where(order => order.Id == new Domain.Orders.StronglyTypeds.OrderId(orderId))
            .Select(order => order.DeliveredAt)
            .FirstOrDefaultAsync(cancellationToken);

        return Results.Ok(new OrderDetailResponse(
            summary.Id,
            OrderNumberFormatter.Format(summary.OrderNumber),
            summary.Status.ToString(),
            OrderStatusMachine.Label(summary.Status),
            summary.CreatedAt,
            deliveredAt,
            summary.Total,
            summary.ShippingFee,
            summary.CurrencyCode,
            summary.LineCount,
            lines));
    }
}

internal sealed record OrderLineResponse(
    Guid Id,
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    decimal Quantity,
    decimal DiscountPercent,
    decimal Total,
    bool NonReturnable,
    decimal ShippedQuantity,
    decimal CanceledQuantity);

internal sealed record OrderDetailResponse(
    Guid Id,
    string OrderNumber,
    string Status,
    string StatusTitle,
    DateTimeOffset CreatedAt,
    DateTimeOffset? DeliveredAt,
    decimal Total,
    decimal ShippingFee,
    string Currency,
    int LineCount,
    IReadOnlyList<OrderLineResponse> Lines);
