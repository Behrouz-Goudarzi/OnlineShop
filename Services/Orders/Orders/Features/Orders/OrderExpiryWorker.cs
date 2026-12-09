using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Orders.Features.Orders;

/// <summary>
/// Closes orders whose payment window ran out and hands their stock back. Without this the
/// reservation would sit on the shelf forever and the product would look sold out.
/// </summary>
internal sealed class OrderExpiryWorker(IServiceScopeFactory scopes, ILogger<OrderExpiryWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SweepAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "Order expiry sweep failed; it will retry on the next tick.");
            }

            try
            {
                await timer.WaitForNextTickAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task SweepAsync(CancellationToken cancellationToken)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IOrdersDbContext>();
        var ordersDb = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var reservations = scope.ServiceProvider.GetRequiredService<IInventoryReservationService>();
        var coupons = scope.ServiceProvider.GetRequiredService<ICouponService>();
        var slotCapacity = scope.ServiceProvider.GetRequiredService<IShippingSlotReserver>();

        var now = DateTimeOffset.UtcNow;
        var overdue = await db.Set<Order>()
            .Where(order => order.Status == OrderStatus.PendingPayment
                && order.PaymentExpiresAt != null
                && order.PaymentExpiresAt <= now)
            .Take(200)
            .Select(order => order.Id)
            .ToListAsync(cancellationToken);

        foreach (var orderId in overdue)
        {
            await using var transaction = await ordersDb.Database.BeginTransactionAsync(cancellationToken);
            await AcquireOrderTransitionLockAsync(ordersDb, orderId.Value, cancellationToken);

            // The initial ID batch may be stale by the time this worker gets the lock. Re-read
            // under the same transaction-scoped lock used by payment settlement before writing
            // the transition and its append-only timeline row.
            var order = await db.Set<Order>().FirstOrDefaultAsync(candidate =>
                candidate.Id == orderId
                && candidate.Status == OrderStatus.PendingPayment
                && candidate.PaymentExpiresAt != null
                && candidate.PaymentExpiresAt <= now, cancellationToken);
            if (order is null)
            {
                await transaction.CommitAsync(cancellationToken);
                continue;
            }

            order.Expire(now);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            await reservations.ReleaseAsync(order.Id.Value, "payment-window-expired", cancellationToken);
            await coupons.ReleaseAsync(order.Id.Value, "payment-window-expired", cancellationToken);
            if (order.DeliverySlotId is { } slotId && order.DeliveryDate is { } deliveryDate)
                await slotCapacity.ReleaseAsync(slotId, deliveryDate, cancellationToken);
        }

        await reservations.ReleaseExpiredAsync(now, cancellationToken);
    }

    private static async Task AcquireOrderTransitionLockAsync(OrdersDbContext db, Guid orderId,
        CancellationToken cancellationToken)
    {
        // Share the order-scoped lock with OrderPaymentSettler so expiry and payment settlement
        // re-check the status in one serialized order.
        var resource = $"orders.payment-settle.{orderId:N}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @result < 0
            BEGIN
                DECLARE @message nvarchar(400) = CONCAT(N'Could not take the order-expiry lock (code ', @result, N').');
                THROW 51000, @message, 1;
            END
            """, cancellationToken);
    }
}
