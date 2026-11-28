using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Services.Orders.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Orders.Features.Orders;

/// <summary>
/// Called by Payments once a gateway confirms. Orders stays the owner of its own state machine:
/// Payments never writes order rows, it only reports a settled amount.
/// </summary>
internal sealed class OrderPaymentSettler(IOrdersDbContext db, IInventoryReservationService reservations, ICouponService coupons) : IOrderPaymentSettler
{
    public async Task<bool> MarkPaidAsync(Guid orderId, decimal amount, string reference,
        CancellationToken cancellationToken = default)
    {
        // Total is computed from the lines, so they must be loaded before the amount is compared.
        var order = await db.Set<Order>()
            .Include(item => item.Lines)
            .FirstOrDefaultAsync(item => item.Id == OrderId.From(orderId), cancellationToken);
        if (order is null) return false;

        // A repeated callback for the same order is a success, not an error.
        if (order.Status == OrderStatus.Paid) return true;
        if (order.Status != OrderStatus.PendingPayment) return false;

        // The gateway amount must match what the order is worth; a mismatch is a tampered callback.
        if (decimal.Round(order.Total, 2) != decimal.Round(amount, 2)) return false;

        order.MarkPaid();
        await db.SaveChangesAsync(cancellationToken);
        await reservations.ConsumeAsync(orderId, cancellationToken);
        // D-10: the coupon use is counted only now, with a conditional update that respects the
        // global limit. If the limit was reached meanwhile the redemption is released instead.
        await coupons.ConsumeAsync(orderId, cancellationToken);
        return true;
    }
}
