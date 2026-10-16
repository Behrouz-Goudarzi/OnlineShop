using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Inventory.Domain.Purchasing;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Inventory.Domain.Stock;
using OnlineShop.Services.Inventory.Domain.Stock.Enumerations;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Inventory.Features.Purchasing.Commands;
internal static class ReceivePurchaseReceipt
{
    internal static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints)
    { endpoints.MapPost("/api/inventory/purchase-receipts/{receiptId:guid}/receive", async (Guid receiptId, IInventoryDbContext db, CancellationToken ct) => { var receipt = await db.Set<PurchaseReceipt>().Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == new PurchaseReceiptId(receiptId), ct) ?? throw new KeyNotFoundException("Purchase receipt not found."); var receivedAt = DateTimeOffset.UtcNow; receipt.Receive(receivedAt); foreach (var line in receipt.Lines) db.Set<StockLedgerEntry>().Add(StockLedgerEntry.Record(line.ProductId, receipt.DestinationLocationId, line.Quantity.Value, StockMovementKind.PurchaseReceipt, receivedAt, receipt.InvoiceNumber)); await db.SaveChangesAsync(ct); return Results.Ok(); }).WithName("ReceivePurchaseReceipt"); return endpoints; }
}
