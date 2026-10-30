using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
namespace OnlineShop.Services.Orders.Features.Orders.Queries.GetOrders;
internal static class GetOrdersHandler
{
    internal static async Task<IReadOnlyList<OrderListItem>> HandleAsync(IOrdersDbContext db, System.Security.Claims.ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        var query = db.Query<Order>();
        if (!principal.IsInRole("BackOffice") && !principal.IsInRole("Admin"))
        {
            if (!Guid.TryParse(principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var customerId))
                return Array.Empty<OrderListItem>();
            query = query.Where(x => x.CustomerId == customerId);
        }
        var rows = await query.OrderByDescending(x => x.CreatedAt).Select(x => new { x.Id, x.CustomerName, x.CreatedAt, Type = (int)x.Status, Total = x.Lines.Sum(line => line.UnitPrice * line.Quantity) + x.ShippingFee, LineCount = x.Lines.Count, x.PaymentChannelId, x.ShippingMethodId, x.ShippingZoneId, x.DeliverySlotId, x.ShippingFee, x.Currency }).ToListAsync(cancellationToken);
        return rows.Select(x => new OrderListItem(x.Id.Value, x.CustomerName, x.CreatedAt, ((OrderStatus)x.Type).ToString(), x.Total, x.LineCount, x.PaymentChannelId.HasValue ? x.PaymentChannelId.Value.Value : null, x.ShippingMethodId, x.ShippingZoneId, x.DeliverySlotId, x.ShippingFee, x.Currency.Code)).ToArray();
    }
}
