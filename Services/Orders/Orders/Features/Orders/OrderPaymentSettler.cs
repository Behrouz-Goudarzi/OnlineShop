using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Services.Orders.Persistence;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.ValueObjects;

namespace OnlineShop.Services.Orders.Features.Orders;

/// <summary>
/// Called by Payments once a gateway confirms. Orders stays the owner of its own state machine:
/// Payments never writes order rows, it only reports a settled amount. The sales invoice is issued
/// here, in the single place an order becomes paid, so a retried callback cannot skip or duplicate it.
/// </summary>
internal sealed class OrderPaymentSettler(IOrdersDbContext db, IInventoryReservationService reservations,
    ICouponService coupons, ISalesInvoiceService invoices, ILoyaltyService loyalty,
    ILogger<OrderPaymentSettler> logger) : IOrderPaymentSettler
{
    public async Task<bool> MarkPaidAsync(Guid orderId, decimal amount, string currency, string reference,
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

        // Read the raw persisted code: the Order value converter intentionally has a display-safe
        // IRR fallback for unknown legacy values, which is unsafe for settlement decisions.
        var orderCurrency = await db.GetStoredCurrencyCodeAsync(orderId, cancellationToken);

        // Compare in the transaction's explicitly recorded unit. TOM/TOM is retained for existing
        // transactions; an IRR payment for a TOM order is compared after the defined 10:1 conversion.
        // Do not let Currency.FromCode turn an unknown transaction code into IRR here.
        var paymentCurrency = string.IsNullOrWhiteSpace(currency) ? string.Empty : currency.Trim().ToUpperInvariant();
        var expectedAmount = paymentCurrency switch
        {
            Currency.IranRial when orderCurrency == Currency.IranToman =>
                Money.FromToman(order.Total).ToRial().Amount,
            Currency.IranRial when orderCurrency == Currency.IranRial => order.Total,
            Currency.IranToman when orderCurrency == Currency.IranToman => order.Total,
            _ => (decimal?)null
        };
        // Keep the existing two-decimal comparison; this change adds no new rounding rule.
        if (expectedAmount is null || decimal.Round(expectedAmount.Value, 2) != decimal.Round(amount, 2))
            return false;

        order.MarkPaid($"payment:{reference}");
        await db.SaveChangesAsync(cancellationToken);
        await reservations.ConsumeAsync(orderId, cancellationToken);
        // D-10: the coupon use is counted only now, with a conditional update that respects the
        // global limit. If the limit was reached meanwhile the redemption is released instead.
        await coupons.ConsumeAsync(orderId, cancellationToken);
        // §7: the invoice and its journal entry are issued the moment the money is confirmed.
        await TryIssueInvoiceAsync(order, cancellationToken);
        // §9: the club earns on the paid amount and a pending referral pays out on this first order.
        await TryAwardLoyaltyAsync(order, cancellationToken);
        return true;
    }

    /// <summary>
    /// The money is already captured, so a club failure must never turn a paid order into a failed
    /// callback. The points are earned by a keyed movement, so a retried callback cannot double them.
    /// </summary>
    private async Task TryAwardLoyaltyAsync(Order order, CancellationToken cancellationToken)
    {
        if (order.CustomerId is not { } customerId || customerId == Guid.Empty) return;
        try
        {
            await loyalty.EarnOnOrderAsync(customerId, order.Id.Value, order.Total, cancellationToken);
            await loyalty.RewardReferralAsync(customerId, order.Id.Value, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Loyalty award failed for order {OrderId}; the payment stands.", order.Id.Value);
        }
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
