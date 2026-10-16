using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Inventory.Domain.Stock;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Inventory.Features.Stock.Queries;
internal sealed record StockLedgerItem(Guid Id, Guid ProductId, Guid LocationId, decimal SignedQuantity, string Kind, DateTimeOffset OccurredAt, string Reference);
internal static class GetStockLedger
{
    internal static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints)
    { endpoints.MapGet("/api/inventory/ledger", async (IInventoryDbContext db, CancellationToken ct) => Results.Ok(await db.Query<StockLedgerEntry>().OrderByDescending(x => x.OccurredAt).Take(200).Select(x => new StockLedgerItem(x.Id.Value, x.ProductId.Value, x.LocationId.Value, x.IsInbound ? x.Quantity.Value : -x.Quantity.Value, x.Kind.Name, x.OccurredAt, x.Reference)).ToListAsync(ct))).WithName("GetStockLedger"); return endpoints; }
}
