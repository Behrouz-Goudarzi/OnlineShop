using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Orders.Features.Orders;

/// <summary>
/// Provider for <see cref="IOrderReturnReader"/>. Returns only the fields the returns module needs,
/// and filters by customer when one is supplied, so a customer can never read someone else's order.
/// </summary>
internal sealed class OrderReturnReader(IOrdersDbContext db) : IOrderReturnReader
{
    public async Task<OrderReturnSnapshot?> GetAsync(Guid orderId, Guid? customerId,
        CancellationToken cancellationToken = default)
    {
        var query = db.Query<Order>().Where(order => order.Id == new Domain.Orders.StronglyTypeds.OrderId(orderId));
        if (customerId.HasValue) query = query.Where(order => order.CustomerId == customerId);

        return await query
            .Select(order => new OrderReturnSnapshot(
                order.Id.Value,
                order.CustomerId,
                order.Status.ToString(),
                order.CreatedAt,
                order.DeliveredAt,
                order.Currency.Code,
                order.ShippingFee,
                order.OrderDiscount,
                order.Lines.Select(line => new OrderReturnLine(
                    line.ProductId.Value,
                    line.ProductName,
                    line.Quantity,
                    line.UnitPrice,
                    line.DiscountPercent,
                    decimal.Round(line.UnitPrice * line.Quantity, 0)
                        - decimal.Round(decimal.Round(line.UnitPrice * line.Quantity, 0) * line.DiscountPercent / 100m, 0),
                    line.NonReturnable))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
