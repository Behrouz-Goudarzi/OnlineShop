using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Inventory.Domain.Locations;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Inventory.Features.Locations.Queries;
internal sealed record StockLocationItem(Guid Id, string Name, string Kind, string KindTitle, string? Address, bool IsActive);
internal static class GetStockLocations
{
    internal static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/inventory/locations", async (IInventoryDbContext db, CancellationToken ct) => Results.Ok(await db.Query<StockLocation>().OrderBy(x => x.Name).Select(x => new StockLocationItem(x.Id.Value, x.Name, x.Kind.Name, x.Kind.Title, x.Address, x.IsActive)).ToListAsync(ct))).WithName("GetStockLocations"); return endpoints;
    }
}
