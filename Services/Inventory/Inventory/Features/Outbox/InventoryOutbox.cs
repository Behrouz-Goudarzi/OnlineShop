using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Inventory.Domain.Outbox;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Inventory.Domain.Stock;
using OnlineShop.Services.Inventory.Persistence;

namespace OnlineShop.Services.Inventory.Features.Outbox;

/// <summary>
/// Writes the inventory events that must survive a crash: they are added to the same
/// <c>SaveChanges</c> as the stock movement they describe, so the movement and its notification
/// can never disagree. The dispatcher reads them later.
/// </summary>
internal static class InventoryOutbox
{
    internal const string LowStock = "LowStock";
    internal const string BackInStock = "BackInStock";

    /// <summary>
    /// Queues one back-in-stock job for the product when somebody is waiting. The payload is the
    /// product id, so the dispatcher sends one batched run per product instead of one per customer.
    /// </summary>
    internal static async Task QueueBackInStockIfWaitingAsync(IInventoryDbContext db, Guid productId,
        CancellationToken cancellationToken)
    {
        var key = CatalogProductId.From(productId);
        var waiting = await db.Query<BackInStockSubscription>()
            .AnyAsync(subscription => subscription.ProductId == key && subscription.NotifiedAt == null,
                cancellationToken);
        if (!waiting) return;

        var payload = productId.ToString("N");
        var alreadyQueued = await db.Query<OutboxMessage>()
            .AnyAsync(message => message.Type == BackInStock && message.ProcessedAt == null && message.Payload == payload,
                cancellationToken);
        if (alreadyQueued) return;

        db.Set<OutboxMessage>().Add(OutboxMessage.Create(BackInStock, payload, DateTimeOffset.UtcNow));
    }

    /// <summary>Queues a low-stock alert once per product and balance, so a retry cannot spam the admin.</summary>
    internal static void QueueLowStock(IInventoryDbContext db, Guid productId, decimal remaining, int threshold)
    {
        if (remaining > threshold) return;
        var payload = $"{productId:N}|{remaining:0.####}";
        var alreadyQueued = db.Query<OutboxMessage>()
            .Any(message => message.Type == LowStock && message.ProcessedAt == null && message.Payload == payload);
        if (alreadyQueued) return;

        db.Set<OutboxMessage>().Add(OutboxMessage.Create(LowStock, payload, DateTimeOffset.UtcNow));
    }
}
