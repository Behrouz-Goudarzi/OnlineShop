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
/// Orders owns the immutable link between an order and the payment attempt that first settled it.
/// The link and Paid transition commit together; downstream module effects run only after that commit.
/// </summary>
internal sealed class OrderPaymentSettler(OrdersDbContext db, IInventoryReservationService reservations,
    ICouponService coupons, ISalesInvoiceService invoices, ILoyaltyService loyalty,
    ILogger<OrderPaymentSettler> logger) : IOrderPaymentSettler
{
    public async Task<OrderPaymentSettlementResult> MarkPaidAsync(Guid orderId, Guid paymentTransactionId,
        decimal amount, string currency, string reference, CancellationToken cancellationToken = default)
    {
        Order? order;
        OrderPaymentSettlementResult result;

        // The Orders-local transaction-scoped lock is the cross-process writer serialization point.
        // Payments has its own lock, but it cannot make this Orders write atomic or write-once.
        await using (var transaction = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            await AcquireOrderLockAsync(db, orderId, cancellationToken);
            order = await db.Orders
                .Include(item => item.Lines)
                .Include(item => item.Timeline)
                .FirstOrDefaultAsync(item => item.Id == OrderId.From(orderId), cancellationToken);

            if (order is null || paymentTransactionId == Guid.Empty
                || !await MatchesStoredPaymentAsync(order, amount, currency, cancellationToken))
            {
                result = OrderPaymentSettlementResult.NotPayable;
            }
            else if (order.SettledPaymentTransactionId == paymentTransactionId)
            {
                // A Payments commit may have failed after Orders committed. This exact id is proof
                // that this attempt already won; do not repeat inventory, invoice, coupon or points.
                result = OrderPaymentSettlementResult.AlreadySettledByThisPayment;
            }
            else if (IsPreviouslyPaid(order.Status))
            {
                result = order.SettledPaymentTransactionId is null
                    ? OrderPaymentSettlementResult.LegacyAttributionUnknown
                    : OrderPaymentSettlementResult.AlreadySettledByDifferentPayment;
            }
            else if (order.Status != OrderStatus.PendingPayment || order.SettledPaymentTransactionId is not null)
            {
                result = OrderPaymentSettlementResult.NotPayable;
            }
            else
            {
                order.MarkPaid(paymentTransactionId, $"payment:{reference}");
                await db.SaveChangesAsync(cancellationToken);
                // The status and transaction id are now one durable Orders fact.
                await transaction.CommitAsync(cancellationToken);
                result = OrderPaymentSettlementResult.SettledByThisPayment;
            }

            if (result != OrderPaymentSettlementResult.SettledByThisPayment)
                await transaction.CommitAsync(cancellationToken);
        }

        if (result != OrderPaymentSettlementResult.SettledByThisPayment)
            return result;

        // These module-owned effects intentionally happen after Orders' settlement commit. A replay
        // of the same payment only finalizes its Payments record and never replays these operations.
        await reservations.ConsumeAsync(orderId, cancellationToken);
        await coupons.ConsumeAsync(orderId, cancellationToken);
        await TryIssueInvoiceAsync(order!, cancellationToken);
        await TryAwardLoyaltyAsync(order!, cancellationToken);
        return result;
    }

    private async Task<bool> MatchesStoredPaymentAsync(Order order, decimal amount, string currency,
        CancellationToken cancellationToken)
    {
        // Read the raw persisted code: Currency.FromCode has a display-safe IRR fallback that is
        // unsafe for settlement decisions.
        var orderCurrency = await db.GetStoredCurrencyCodeAsync(order.Id.Value, cancellationToken);
        var paymentCurrency = string.IsNullOrWhiteSpace(currency) ? string.Empty : currency.Trim().ToUpperInvariant();
        var expectedAmount = paymentCurrency switch
        {
            Currency.IranRial when orderCurrency == Currency.IranToman =>
                Money.FromToman(order.Total).ToRial().Amount,
            Currency.IranRial when orderCurrency == Currency.IranRial => order.Total,
            Currency.IranToman when orderCurrency == Currency.IranToman => order.Total,
            _ => (decimal?)null
        };
        // Keep the established two-decimal comparison; no new rounding rule is introduced.
        return expectedAmount is not null
            && decimal.Round(expectedAmount.Value, 2) == decimal.Round(amount, 2);
    }

    private static bool IsPreviouslyPaid(OrderStatus status) => status is
        OrderStatus.Paid or OrderStatus.Processing or OrderStatus.PartiallyShipped or
        OrderStatus.Shipped or OrderStatus.Delivered or OrderStatus.DeliveryFailed or OrderStatus.Refunded;

    private static async Task AcquireOrderLockAsync(OrdersDbContext db, Guid orderId,
        CancellationToken cancellationToken)
    {
        var resource = $"orders.payment-settle.{orderId:N}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @result < 0
            BEGIN
                DECLARE @message nvarchar(400) = CONCAT(N'Could not take the Orders settlement lock (code ', @result, N').');
                THROW 51000, @message, 1;
            END
            """, cancellationToken);
    }

    /// <summary>
    /// The money is already captured, so a club failure must never turn a paid order into a failed
    /// callback. The points are earned by a keyed movement, so a later independent path cannot double them.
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
    /// A closed accounting period must never turn a successful payment into a failed callback.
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
