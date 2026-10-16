using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Inventory.Domain.Stock;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Inventory.Features.Stock.Queries;

internal sealed record StockBalanceItem(Guid ProductId, Guid LocationId, decimal Quantity);
internal static class GetStockBalances
{
    internal static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/inventory/balances", async (IInventoryDbContext db, CancellationToken ct) => 
        Results.Ok(await db.Query<StockLedgerEntry>()
        .GroupBy(x => new { ProductId = x.ProductId, LocationId = x.LocationId })
        .Select(group => new StockBalanceItem(group.Key.ProductId.Value, group.Key.LocationId.Value, group.Sum(x => x.IsInbound ? x.Quantity.Value : -x.Quantity.Value))).ToListAsync(ct))).WithName("GetStockBalances"); return endpoints;
    }
}
