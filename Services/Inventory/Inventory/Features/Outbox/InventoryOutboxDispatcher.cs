using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OnlineShop.Services.Inventory.Domain.Outbox;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Inventory.Domain.Stock;
using OnlineShop.Services.Inventory.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Inventory.Features.Outbox;

/// <summary>
/// Drains the inventory outbox. A back-in-stock job notifies at most
/// <see cref="InventoryOptions.BackInStockBatchSize"/> waiting customers per tick, so one restock of a
/// popular product cannot flood the mail or SMS provider; the remaining customers are served on the
/// next tick from the same message. A failing message keeps its error and is retried until
/// <see cref="InventoryOptions.MaxDispatchAttempts"/>, then stays visible as failed for the admin.
/// </summary>
internal sealed class InventoryOutboxDispatcher(IServiceScopeFactory scopes, IOptions<InventoryOptions> options,
    ILogger<InventoryOutboxDispatcher> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DispatchAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "Inventory outbox dispatch failed; it will retry on the next tick.");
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

    private async Task DispatchAsync(CancellationToken cancellationToken)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IInventoryDbContext>();
        var inventoryDb = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
        var sink = scope.ServiceProvider.GetRequiredService<INotificationSink>();
        var settings = options.Value;

        await using var transaction = await inventoryDb.Database.BeginTransactionAsync(cancellationToken);
        if (!await TryAcquireDispatchLockAsync(inventoryDb, cancellationToken))
        {
            await transaction.RollbackAsync(cancellationToken);
            return;
        }

        var pending = await db.Set<OutboxMessage>()
            .Where(message => message.ProcessedAt == null && message.Attempts < settings.MaxDispatchAttempts)
            .OrderBy(message => message.OccurredAt)
            .Take(100)
            .ToListAsync(cancellationToken);

        foreach (var message in pending)
        {
            try
            {
                var completed = message.Type switch
                {
                    InventoryOutbox.BackInStock => await NotifyWaitingCustomersAsync(db, sink, settings, message,
                        cancellationToken),
                    InventoryOutbox.LowStock => await AlertLowStockAsync(sink, settings, message, cancellationToken),
                    _ => true
                };

                if (completed) message.MarkProcessed(DateTimeOffset.UtcNow);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                message.MarkFailed(exception.Message);
                logger.LogWarning(exception, "Inventory outbox message {MessageId} ({Type}) failed.", message.Id.Value,
                    message.Type);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static async Task<bool> TryAcquireDispatchLockAsync(InventoryDbContext db,
        CancellationToken cancellationToken)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.Transaction = db.Database.CurrentTransaction!.GetDbTransaction();
        command.CommandText = "DECLARE @result int; EXEC @result = sys.sp_getapplock " +
                             "@Resource = N'InventoryOutboxDispatcher', @LockMode = N'Exclusive', " +
                             "@LockOwner = N'Transaction', @LockTimeout = 0; SELECT @result;";
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is not null && Convert.ToInt32(result) >= 0;
    }

    private static async Task<bool> NotifyWaitingCustomersAsync(IInventoryDbContext db, INotificationSink sink,
        InventoryOptions settings, OutboxMessage message, CancellationToken cancellationToken)
    {
        if (!Guid.TryParseExact(message.Payload, "N", out var productId)) return true;

        var key = CatalogProductId.From(productId);
        var waiting = await db.Set<BackInStockSubscription>()
            .Where(subscription => subscription.ProductId == key && subscription.NotifiedAt == null)
            .OrderBy(subscription => subscription.CreatedAt)
            .Take(Math.Max(1, settings.BackInStockBatchSize))
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        foreach (var subscription in waiting)
        {
            await sink.SendAsync(new NotificationMessage(NotificationChannel.Email, subscription.Email,
                "کالای مورد انتظار شما موجود شد",
                "کالایی که منتظر آن بودید دوباره موجود شده است. برای ثبت سفارش به فروشگاه مراجعه کنید."),
                cancellationToken);
            subscription.MarkNotified(now);
        }

        // More customers are still waiting: keep the message pending so the next tick serves them.
        var remaining = await db.Query<BackInStockSubscription>()
            .AnyAsync(subscription => subscription.ProductId == key && subscription.NotifiedAt == null,
                cancellationToken);
        return !remaining;
    }

    private static async Task<bool> AlertLowStockAsync(INotificationSink sink, InventoryOptions settings,
        OutboxMessage message, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(settings.LowStockAlertRecipient)) return true;

        await sink.SendAsync(new NotificationMessage(NotificationChannel.Email, settings.LowStockAlertRecipient,
            "هشدار موجودی کم", $"موجودی کالا به حد آستانه رسیده است ({message.Payload})."),
            cancellationToken);
        return true;
    }
}
