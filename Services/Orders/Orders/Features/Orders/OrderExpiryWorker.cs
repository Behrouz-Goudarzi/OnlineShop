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
        var reservations = scope.ServiceProvider.GetRequiredService<IInventoryReservationService>();
        var coupons = scope.ServiceProvider.GetRequiredService<ICouponService>();
        var slotCapacity = scope.ServiceProvider.GetRequiredService<IShippingSlotReserver>();

        var now = DateTimeOffset.UtcNow;
        var overdue = await db.Set<Order>()
            .Where(order => order.Status == OrderStatus.PendingPayment
                && order.PaymentExpiresAt != null
                && order.PaymentExpiresAt <= now)
            .Take(200)
            .ToListAsync(cancellationToken);

        foreach (var order in overdue)
        {
            order.Expire(now);
            await db.SaveChangesAsync(cancellationToken);
            await reservations.ReleaseAsync(order.Id.Value, "payment-window-expired", cancellationToken);
            await coupons.ReleaseAsync(order.Id.Value, "payment-window-expired", cancellationToken);
            if (order.DeliverySlotId is { } slotId && order.DeliveryDate is { } deliveryDate)
                await slotCapacity.ReleaseAsync(slotId, deliveryDate, cancellationToken);
        }

        await reservations.ReleaseExpiredAsync(now, cancellationToken);
    }
}
