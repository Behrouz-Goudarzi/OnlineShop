using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Services.Orders.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Orders.Features.Orders;

internal sealed class OrderPaymentReader(IOrdersDbContext db) : IOrderPaymentReader
{
    public async Task<OrderPaymentInfo?> GetAsync(Guid orderId, Guid? customerId, CancellationToken cancellationToken = default)
    {
        // Total is computed from the lines, so the lines must be loaded; a projection would send 0.
        var order = await db.Set<Order>().AsNoTracking()
            .Include(item => item.Lines)
            .FirstOrDefaultAsync(item => item.Id == OrderId.From(orderId), cancellationToken);

        if (order is null) return null;
        // A customer may only pay their own order; the back office may settle any of them.
        if (customerId.HasValue && order.CustomerId != customerId) return null;

        // The value converter maps unknown stored codes to IRR. Preserve the database value at the
        // payment boundary so an unsupported code can never authorize a financial action as IRR.
        var currencyCode = await db.GetStoredCurrencyCodeAsync(orderId, cancellationToken) ?? string.Empty;
        return new OrderPaymentInfo(order.Id.Value, order.Total, currencyCode, order.Status.ToString(),
            order.Status == OrderStatus.PendingPayment, order.CustomerId, order.SettledPaymentTransactionId);
    }
}
