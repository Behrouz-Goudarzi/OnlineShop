using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Inventory.Domain.Purchasing;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Inventory.Features.Purchasing.Commands;
internal sealed record AddPurchaseReceiptLineRequest(Guid ProductId, decimal Quantity, decimal UnitCost, string Currency);
internal static class AddPurchaseReceiptLine
{
    internal static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints)
    { endpoints.MapPost("/api/inventory/purchase-receipts/{receiptId:guid}/lines", async (Guid receiptId, AddPurchaseReceiptLineRequest request, IInventoryDbContext db, CancellationToken ct) => { var receipt = await db.Set<PurchaseReceipt>().FirstOrDefaultAsync(x => x.Id == new PurchaseReceiptId(receiptId), ct) ?? throw new KeyNotFoundException("Purchase receipt not found."); receipt.AddLine(CatalogProductId.From(request.ProductId), request.Quantity, request.UnitCost, request.Currency); await db.SaveChangesAsync(ct); return Results.Ok(); }).WithName("AddPurchaseReceiptLine"); return endpoints; }
}
