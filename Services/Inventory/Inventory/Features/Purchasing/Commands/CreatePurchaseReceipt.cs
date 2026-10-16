using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Inventory.Domain.Purchasing;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Inventory.Features.Purchasing.Commands;
internal sealed record CreatePurchaseReceiptRequest(Guid SupplierId, Guid DestinationLocationId, string InvoiceNumber, DateTimeOffset PurchasedAt);
internal static class CreatePurchaseReceipt
{
    internal static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints)
    { endpoints.MapPost("/api/inventory/purchase-receipts", async (CreatePurchaseReceiptRequest request, IInventoryDbContext db, CancellationToken ct) => { var receipt = PurchaseReceipt.Create(new SupplierId(request.SupplierId), new StockLocationId(request.DestinationLocationId), request.InvoiceNumber, request.PurchasedAt); db.Set<PurchaseReceipt>().Add(receipt); await db.SaveChangesAsync(ct); return Results.Created($"/api/inventory/purchase-receipts/{receipt.Id.Value}", new { receipt.Id.Value }); }).WithName("CreatePurchaseReceipt"); return endpoints; }
}
