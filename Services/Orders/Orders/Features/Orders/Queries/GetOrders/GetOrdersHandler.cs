using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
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
        // D-01: the list total uses the same whole-Rial half-up arithmetic as OrderLine.Total, so
        // the admin list can never disagree with the order detail by a rounding unit.
        var rows = await query.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).Select(x => new { x.Id, x.CustomerName, x.CreatedAt, Type = (int)x.Status, Total = x.Lines.Sum(line => decimal.Round(line.UnitPrice * line.Quantity, 0) - decimal.Round(decimal.Round(line.UnitPrice * line.Quantity, 0) * line.DiscountPercent / 100m, 0)) + x.ShippingFee, LineCount = x.Lines.Count, x.PaymentChannelId, x.ShippingMethodId, x.ShippingZoneId, x.DeliverySlotId, x.ShippingFee, x.Currency }).ToListAsync(cancellationToken);
        return new OrderPage(rows.Select(x => new OrderListItem(x.Id.Value, x.CustomerName, x.CreatedAt, ((OrderStatus)x.Type).ToString(), x.Total, x.LineCount, x.PaymentChannelId.HasValue ? x.PaymentChannelId.Value.Value : null, x.ShippingMethodId, x.ShippingZoneId, x.DeliverySlotId, x.ShippingFee, x.Currency.Code)).ToArray(), page, pageSize, totalCount);
    }
}
