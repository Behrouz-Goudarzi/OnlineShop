using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Inventory.Domain.Locations;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Inventory.Domain.Stock;
using OnlineShop.Services.Inventory.Domain.Stock.Enumerations;
using OnlineShop.Services.Inventory.Persistence;

namespace OnlineShop.Services.Inventory.Features.Stock.Commands;

internal sealed record AdjustStockRequest(Guid ProductId, Guid LocationId, decimal Quantity, string Reason);

/// <summary>Manual correction of a location balance: positive adds stock, negative removes it.</summary>
internal static class AdjustStock
{
    internal static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/inventory/adjustments", async (AdjustStockRequest request, IInventoryDbContext db, CancellationToken ct) =>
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

            var current = await db.Query<StockLedgerEntry>()
                .Where(entry => entry.ProductId == productId && entry.LocationId == locationId)
                .SumAsync(entry => entry.IsInbound ? entry.Quantity.Value : -entry.Quantity.Value, ct);
            if (current + request.Quantity < 0)
                return Results.Problem("موجودی این محل کمتر از مقدار کاهش درخواستی است.", statusCode: StatusCodes.Status400BadRequest);

            db.Set<StockLedgerEntry>().Add(StockLedgerEntry.Record(productId, locationId,
                request.Quantity, StockMovementKind.Adjustment, DateTimeOffset.UtcNow, request.Reason.Trim()));
            await db.SaveChangesAsync(ct);
            return Results.Ok();
        }).WithName("AdjustStock");
        return endpoints;
    }
}
