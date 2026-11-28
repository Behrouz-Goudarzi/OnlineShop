using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Services.Orders.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Orders.Features.Orders;

/// <summary>
/// Called by Payments once a gateway confirms. Orders stays the owner of its own state machine:
/// Payments never writes order rows, it only reports a settled amount. The sales invoice is issued
/// here, in the single place an order becomes paid, so a retried callback cannot skip or duplicate it.
/// </summary>
internal sealed class OrderPaymentSettler(IOrdersDbContext db, IInventoryReservationService reservations,
    ICouponService coupons, ISalesInvoiceService invoices, ILogger<OrderPaymentSettler> logger) : IOrderPaymentSettler
{
    public async Task<bool> MarkPaidAsync(Guid orderId, decimal amount, string reference,
        CancellationToken cancellationToken = default)
    {
        // Total is computed from the lines, so they must be loaded before the amount is compared.
        var order = await db.Set<Order>()
            .Include(item => item.Lines)
            .Include(item => item.Timeline)
            .FirstOrDefaultAsync(item => item.Id == OrderId.From(orderId), cancellationToken);
        if (order is null) return false;

        // A repeated callback for the same order is a success, not an error.
        if (order.Status == OrderStatus.Paid)
        {
            await TryIssueInvoiceAsync(order, cancellationToken);
            return true;
        }
        if (order.Status != OrderStatus.PendingPayment) return false;

        // The gateway amount must match what the order is worth; a mismatch is a tampered callback.
        if (decimal.Round(order.Total, 2) != decimal.Round(amount, 2)) return false;

        order.MarkPaid($"payment:{reference}");
        await db.SaveChangesAsync(cancellationToken);
        await reservations.ConsumeAsync(orderId, cancellationToken);
        // D-10: the coupon use is counted only now, with a conditional update that respects the
        // global limit. If the limit was reached meanwhile the redemption is released instead.
        await coupons.ConsumeAsync(orderId, cancellationToken);
        // §7: the invoice and its journal entry are issued the moment the money is confirmed.
        await TryIssueInvoiceAsync(order, cancellationToken);
        return true;
    }

    /// <summary>
    /// The money is already captured when this runs, so an accounting problem must never turn a
    /// successful payment into a failed callback. A refused issue (for example a closed fiscal
    /// period) is written on the order timeline for the back office and logged; the payment stands.
    /// </summary>
    private async Task TryIssueInvoiceAsync(Order order, CancellationToken cancellationToken)
    {
        try
        {
            await invoices.IssueAsync(InvoiceRequestFactory.From(order, DateTimeOffset.UtcNow), cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Invoice issue failed for order {OrderId}; the payment stands.", order.Id.Value);
            order.AddNote($"صدور فاکتور ناموفق بود: {exception.Message}", "system");
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
