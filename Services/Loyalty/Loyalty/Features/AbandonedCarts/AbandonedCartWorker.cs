using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OnlineShop.Services.Loyalty.Domain.AbandonedCarts.Enumerations;
using OnlineShop.Services.Loyalty.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Loyalty.Features.AbandonedCarts;

/// <summary>
/// D-40: every half hour the worker marks carts that went quiet as abandoned and reminds them,
/// respecting the gap and the cap. It never blocks a request and it never reminds a converted cart.
/// </summary>
internal sealed class AbandonedCartWorker(IServiceScopeFactory scopes, IOptions<LoyaltyOptions> options,
    ILogger<AbandonedCartWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(30));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SweepOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Abandoned cart sweep failed.");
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

    internal Task SweepOnceAsync(CancellationToken cancellationToken) => SweepAsync(cancellationToken);

    private async Task SweepAsync(CancellationToken cancellationToken)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
        var notifications = scope.ServiceProvider.GetRequiredService<INotificationSink>();
        var settings = options.Value;
        var now = DateTimeOffset.UtcNow;
        var idleBefore = now.AddHours(-settings.AbandonedAfterHours);
        var closeBefore = now.AddDays(-settings.CloseAfterDays);

        var carts = await db.Set<Domain.AbandonedCarts.AbandonedCart>()
            .Where(cart => cart.Status == AbandonedCartStatus.Open || cart.Status == AbandonedCartStatus.Reminded)
            .Where(cart => cart.LastActivityAt <= idleBefore)
            .OrderBy(cart => cart.LastActivityAt)
            .Take(200)
            .ToListAsync(cancellationToken);

        foreach (var cart in carts)
        {
            if (cart.LastActivityAt <= closeBefore)
            {
                cart.Close();
                continue;
            }
            if (cart.ReminderCount >= settings.MaxReminders) continue;
            if (cart.LastRemindedAt is { } last && last.AddHours(settings.ReminderGapHours) > now) continue;

            cart.MarkReminded(now);
            if (cart.UserId is { } userId)
                await notifications.SendAsync(new NotificationMessage(NotificationChannel.InApp, userId.ToString(),
                    "سبد خرید شما منتظر است", "کالاهای سبد شما هنوز سفارش نشده‌اند؛ سفارش را کامل کنید."),
                    cancellationToken);
        }

        if (carts.Count > 0) await db.SaveChangesAsync(cancellationToken);
    }
}
