using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Orders.Domain.Orders;
namespace OnlineShop.Services.Orders.Features.Orders.Queries.GetOrders;
internal static class GetOrdersHandler
{
    internal static async Task<OrderPage> HandleAsync(IOrdersDbContext db, System.Security.Claims.ClaimsPrincipal principal, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.Query<Order>();
        if (!principal.IsInRole("BackOffice") && !principal.IsInRole("Admin"))
        {
            if (!Guid.TryParse(principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var customerId))
                return new OrderPage(Array.Empty<OrderListItem>(), page, pageSize, 0);
            query = query.Where(x => x.CustomerId == customerId);
        }
        var totalCount = await query.CountAsync(cancellationToken);
        // D-01: one shared projection keeps the whole-Rial half-up arithmetic in SQL, so the list,
        // the order detail and the idempotent replay can never disagree.
        var rows = await query.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).SelectSummary().ToListAsync(cancellationToken);
        return new OrderPage(rows.Select(x => new OrderListItem(x.Id, x.CustomerName, x.CreatedAt, x.Status.ToString(), x.Total, x.LineCount, x.PaymentChannelId, x.ShippingMethodId, x.ShippingZoneId, x.DeliverySlotId, x.ShippingFee, x.CurrencyCode)).ToArray(), page, pageSize, totalCount);
    }
}
