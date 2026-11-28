using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Inventory.Domain.Outbox;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Inventory.Domain.Stock;
using OnlineShop.Services.Inventory.Features.Outbox;
using OnlineShop.Services.Inventory.Persistence;

namespace OnlineShop.Services.Inventory.Features.Stock;

internal sealed record BackInStockRequest(string? Email);

internal sealed record BackInStockRow(Guid ProductId, int Waiting, DateTimeOffset OldestRequestAt);

internal sealed record OutboxRow(Guid Id, string Type, string Payload, DateTimeOffset OccurredAt, int Attempts,
    string? LastError);

/// <summary>
/// "Tell me when it is back" plus the admin views that show the waiting queue and the outbox.
/// Subscribing is idempotent per (product, email), so a double click does not queue the person twice.
/// </summary>
internal static class BackInStockEndpoints
{
    internal static IEndpointRouteBuilder MapBackInStockEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/products/{productId:guid}/back-in-stock", SubscribeAsync)
            .AllowAnonymous()
            .RequireRateLimiting("public-write")
            .WithName("SubscribeBackInStock");

        var admin = endpoints.MapGroup("").RequireAuthorization("Warehouse");
        admin.MapGet("/api/inventory/back-in-stock", ListAsync).WithName("GetBackInStockQueue");
        admin.MapPost("/api/inventory/back-in-stock/{productId:guid}/notify", NotifyAsync).WithName("NotifyBackInStock");
        admin.MapGet("/api/inventory/outbox", OutboxAsync).WithName("GetInventoryOutbox");
        return endpoints;
    }

    private static async Task<IResult> SubscribeAsync(Guid productId, BackInStockRequest request, IInventoryDbContext db,
        CancellationToken cancellationToken)
    {
        if (productId == Guid.Empty)
            return Results.Problem("شناسه کالا معتبر نیست.", statusCode: StatusCodes.Status400BadRequest);

        var email = request.Email?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@') || email.Length > 320)
            return Results.Problem("ایمیل معتبر وارد کنید.", statusCode: StatusCodes.Status400BadRequest);

        var key = CatalogProductId.From(productId);
        var existing = await db.Set<BackInStockSubscription>()
            .FirstOrDefaultAsync(subscription => subscription.ProductId == key && subscription.Email == email,
                cancellationToken);
        if (existing is not null)
            return Results.Ok(new { subscribed = true, alreadyWaiting = true });

        db.Set<BackInStockSubscription>().Add(BackInStockSubscription.Create(key, email, DateTimeOffset.UtcNow));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // A concurrent click won the unique index: the customer is waiting either way.
            return Results.Ok(new { subscribed = true, alreadyWaiting = true });
        }

        return Results.Ok(new { subscribed = true, alreadyWaiting = false });
    }

    private static async Task<IResult> ListAsync(IInventoryDbContext db, CancellationToken cancellationToken)
    {
        var rows = await db.Query<BackInStockSubscription>()
            .Where(subscription => subscription.NotifiedAt == null)
            .GroupBy(subscription => subscription.ProductId)
            .Select(group => new
            {
                ProductId = group.Key,
                Waiting = group.Count(),
                OldestRequestAt = group.Min(subscription => subscription.CreatedAt)
            })
            .OrderByDescending(row => row.Waiting)
            .Take(200)
            .ToListAsync(cancellationToken);

        return Results.Ok(rows.Select(row => new BackInStockRow(row.ProductId.Value, row.Waiting, row.OldestRequestAt))
            .ToArray());
    }

    private static async Task<IResult> NotifyAsync(Guid productId, IInventoryDbContext db,
        CancellationToken cancellationToken)
    {
        await InventoryOutbox.QueueBackInStockIfWaitingAsync(db, productId, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new { queued = true });
    }

    private static async Task<IResult> OutboxAsync(IInventoryDbContext db, string? status,
        CancellationToken cancellationToken)
    {
        IQueryable<OutboxMessage> query = db.Query<OutboxMessage>();
        query = status?.ToLowerInvariant() switch
        {
            "failed" => query.Where(message => message.ProcessedAt == null && message.LastError != null),
            "processed" => query.Where(message => message.ProcessedAt != null),
            _ => query.Where(message => message.ProcessedAt == null)
        };

        var rows = await query.OrderBy(message => message.OccurredAt).Take(200)
            .Select(message => new OutboxRow(message.Id.Value, message.Type, message.Payload, message.OccurredAt,
                message.Attempts, message.LastError))
            .ToListAsync(cancellationToken);
        return Results.Ok(rows);
    }
}
