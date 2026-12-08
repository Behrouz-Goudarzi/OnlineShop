using System.Data;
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

namespace OnlineShop.Services.Inventory.Features.Stock.Commands;

internal sealed record StocktakeCount(Guid ProductId, decimal CountedQuantity);
internal sealed record RecordStocktakeRequest(Guid LocationId, string Reference, IReadOnlyList<StocktakeCount> Counts);

internal static class RecordStocktake
{
    internal static IEndpointRouteBuilder MapRecordStocktake(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/inventory/stocktakes", HandleAsync).WithName("RecordStocktake");
        endpoints.MapGet("/api/inventory/stocktakes", ListAsync).WithName("GetStocktakes");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(RecordStocktakeRequest request, InventoryDbContext db, CancellationToken ct)
    {
        if (request.LocationId == Guid.Empty || string.IsNullOrWhiteSpace(request.Reference) || request.Reference.Length > 200 ||
            request.Counts is null || request.Counts.Count == 0 || request.Counts.Any(line => line.ProductId == Guid.Empty || line.CountedQuantity < 0) ||
            request.Counts.Select(line => line.ProductId).Distinct().Count() != request.Counts.Count)
            return Results.Problem("محل، مرجع و شمارش‌های یکتای معتبر الزامی هستند.", statusCode: StatusCodes.Status400BadRequest);

        var locationId = new StockLocationId(request.LocationId);
        var locationIsActive = await db.StockLocations
            .Where(location => location.Id == locationId)
            .Select(location => (bool?)location.IsActive)
            .FirstOrDefaultAsync(ct);
        if (locationIsActive is null) return Results.NotFound();
        if (!locationIsActive.Value)
            return Results.Problem("Stock location is inactive.", statusCode: StatusCodes.Status400BadRequest);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        foreach (var id in request.Counts.Select(line => line.ProductId).Order())
        {
            var resource = $"inventory.stocktake.{request.LocationId:N}.{id:N}";
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                DECLARE @result int;
                EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000;
                IF @result < 0 THROW 51000, 'Inventory stocktake lock could not be acquired.', 1;
                """, ct);
        }

        var productIds = request.Counts.Select(line => CatalogProductId.From(line.ProductId)).ToArray();
        var balances = await db.StockLedgerEntries.Where(entry => entry.LocationId == locationId && productIds.Contains(entry.ProductId))
            .GroupBy(entry => entry.ProductId)
            .Select(group => new { ProductId = group.Key, Quantity = group.Sum(entry => entry.IsInbound ? entry.Quantity.Value : -entry.Quantity.Value) })
            .ToDictionaryAsync(row => row.ProductId.Value, row => row.Quantity, ct);
        var now = DateTimeOffset.UtcNow;
        var stocktake = Stocktake.Record(locationId, now, request.Reference.Trim());
        db.Stocktakes.Add(stocktake);
        foreach (var count in request.Counts)
        {
            var productId = CatalogProductId.From(count.ProductId);
            var systemQuantity = balances.GetValueOrDefault(count.ProductId);
            stocktake.AddLine(productId, systemQuantity, count.CountedQuantity);
            var difference = count.CountedQuantity - systemQuantity;
            if (difference == 0) continue;
            db.StockLedgerEntries.Add(StockLedgerEntry.Record(productId, locationId, difference,
                StockMovementKind.Adjustment, now, $"Stocktake {stocktake.Id.Value:N}: {request.Reference.Trim()}"));
            if (difference > 0) await InventoryOutbox.QueueBackInStockIfWaitingAsync(db, count.ProductId, ct);
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Results.Created($"/api/inventory/stocktakes/{stocktake.Id.Value}", ToResponse(stocktake));
    }

    private static async Task<IResult> ListAsync(InventoryDbContext db, CancellationToken ct)
    {
        var rows = await db.Stocktakes.AsNoTracking().Include(item => item.Lines)
            .OrderByDescending(item => item.CountedAt).Take(100).ToListAsync(ct);
        return Results.Ok(rows.Select(ToResponse));
    }

    private static object ToResponse(Stocktake item) => new
    {
        id = item.Id.Value, locationId = item.LocationId.Value, item.Reference, item.CountedAt,
        lines = item.Lines.Select(line => new { productId = line.ProductId.Value, line.SystemQuantity, line.CountedQuantity, line.Difference })
    };
}
