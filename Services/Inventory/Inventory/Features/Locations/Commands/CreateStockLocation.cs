using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Inventory.Domain.Locations;
using OnlineShop.Services.Inventory.Domain.Locations.Enumerations;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Inventory.Features.Locations.Commands;
internal sealed record CreateStockLocationRequest(string Name, string Kind, string? Address = null);
internal static class CreateStockLocation
{
    internal static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/inventory/locations", async (CreateStockLocationRequest request, IInventoryDbContext db, CancellationToken ct) =>
        {
            var kind = Enumeration.GetAll<StockLocationKind>().SingleOrDefault(x => x.Name == request.Kind) ?? throw new ArgumentException("Invalid location kind.");
            var location = StockLocation.Create(request.Name, kind, request.Address); db.Set<StockLocation>().Add(location); await db.SaveChangesAsync(ct);
            return Results.Created($"/api/inventory/locations/{location.Id.Value}", new { location.Id.Value });
        }).WithName("CreateStockLocation"); return endpoints;
    }
}
