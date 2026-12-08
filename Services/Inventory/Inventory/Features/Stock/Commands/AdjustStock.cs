using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Inventory.Domain.Locations;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Inventory.Domain.Stock;
using OnlineShop.Services.Inventory.Domain.Stock.Enumerations;
using OnlineShop.Services.Inventory.Features.Outbox;
using OnlineShop.Services.Inventory.Persistence;
using Microsoft.Extensions.Options;

namespace OnlineShop.Services.Inventory.Features.Stock.Commands;

internal sealed record AdjustStockRequest(Guid ProductId, Guid LocationId, decimal Quantity, string Reason);

internal sealed record AffectedReservation(Guid OrderId, decimal Quantity, DateTimeOffset ExpiresAt);

/// <summary>Manual correction of a location balance: positive adds stock, negative removes it.</summary>
internal static class AdjustStock
{
    internal static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/inventory/adjustments", async (AdjustStockRequest request, IInventoryDbContext db,
            IOptions<InventoryOptions> options, CancellationToken ct) =>
        {
            if (request.ProductId == Guid.Empty || request.LocationId == Guid.Empty)
                return Results.Problem("کالا و محل نگهداری الزامی است.", statusCode: StatusCodes.Status400BadRequest);
            if (request.Quantity == 0)
                return Results.Problem("مقدار اصلاح نمی‌تواند صفر باشد.", statusCode: StatusCodes.Status400BadRequest);
            if (string.IsNullOrWhiteSpace(request.Reason))
                return Results.Problem("دلیل اصلاح موجودی الزامی است.", statusCode: StatusCodes.Status400BadRequest);

            var locationId = new StockLocationId(request.LocationId);
            var productId = CatalogProductId.From(request.ProductId);
            if (!await db.Query<StockLocation>().AnyAsync(item => item.Id == locationId, ct))
                return Results.Problem("محل نگهداری پیدا نشد.", statusCode: StatusCodes.Status400BadRequest);

            if (!await db.Query<StockLocation>().AnyAsync(item => item.Id == locationId && item.IsActive, ct))
                return Results.Problem("Stock location is inactive.", statusCode: StatusCodes.Status400BadRequest);

            var current = await db.Query<StockLedgerEntry>()
                .Where(entry => entry.ProductId == productId && entry.LocationId == locationId)
                .SumAsync(entry => entry.IsInbound ? entry.Quantity.Value : -entry.Quantity.Value, ct);
            if (current + request.Quantity < 0)
                return Results.Problem("موجودی این محل کمتر از مقدار کاهش درخواستی است.", statusCode: StatusCodes.Status400BadRequest);

            db.Set<StockLedgerEntry>().Add(StockLedgerEntry.Record(productId, locationId,
                request.Quantity, StockMovementKind.Adjustment, DateTimeOffset.UtcNow, request.Reason.Trim()));
            if (request.Quantity > 0)
                await InventoryOutbox.QueueBackInStockIfWaitingAsync(db, request.ProductId, ct);
            await db.SaveChangesAsync(ct);

            // A stock-take can push the shelf below what customers already hold. The correction still
            // applies (the shelf is the truth), but the admin must see which orders are now at risk.
            var now = DateTimeOffset.UtcNow;
            var onHand = await db.Query<StockLedgerEntry>()
                .Where(entry => entry.ProductId == productId)
                .SumAsync(entry => entry.IsInbound ? entry.Quantity.Value : -entry.Quantity.Value, ct);
            var reserved = await db.Query<StockReservation>()
                .Where(hold => hold.ProductId == productId && hold.Status == ReservationStatus.Active && hold.ExpiresAt > now)
                .SumAsync(hold => hold.Quantity.Value, ct);

            if (onHand >= reserved)
            {
                InventoryOutbox.QueueLowStock(db, request.ProductId, onHand, options.Value.LowStockThreshold);
                await db.SaveChangesAsync(ct);
                return Results.Ok(new { warning = (string?)null, affectedReservations = Array.Empty<AffectedReservation>() });
            }

            var affected = await db.Query<StockReservation>()
                .Where(hold => hold.ProductId == productId && hold.Status == ReservationStatus.Active && hold.ExpiresAt > now)
                .OrderBy(hold => hold.ExpiresAt)
                .Select(hold => new AffectedReservation(hold.OrderId, hold.Quantity.Value, hold.ExpiresAt))
                .ToListAsync(ct);

            return Results.Ok(new
            {
                warning = "موجودی انبار کمتر از مقدار رزروشده است؛ سفارش‌های فهرست‌شده ممکن است کسر موجودی بخورند.",
                affectedReservations = affected
            });
        }).WithName("AdjustStock");
        return endpoints;
    }
}
