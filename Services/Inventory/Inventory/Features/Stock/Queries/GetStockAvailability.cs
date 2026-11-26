using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Inventory.Features.Stock.Queries;

internal sealed record StockAvailabilityItem(Guid ProductId, decimal OnHand, decimal Reserved, decimal Available);

internal static class GetStockAvailability
{
    internal static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/inventory/availability",
            async (string? productIds, IStockAvailabilityReader reader, CancellationToken ct) =>
            {
                var ids = (productIds ?? string.Empty)
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(value => Guid.TryParse(value, out var id) ? id : Guid.Empty)
                    .Where(id => id != Guid.Empty)
                    .Distinct()
                    .ToArray();
                var stock = await reader.GetAsync(ids, ct);
                return Results.Ok(stock.Values
                    .Select(item => new StockAvailabilityItem(item.ProductId, item.OnHand, item.Reserved, item.Available))
                    .ToArray());
            }).WithName("GetStockAvailability");
        return endpoints;
    }
}
