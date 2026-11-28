using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Inventory.Domain.Purchasing;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Inventory.Domain.Stock;
using OnlineShop.Services.Inventory.Domain.Stock.Enumerations;
using OnlineShop.Services.Inventory.Features.Outbox;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Inventory.Features.Purchasing.Commands.ReceivePurchaseReceipt;

internal static class ReceivePurchaseReceiptHandler
{
    internal static async Task HandleAsync(Guid receiptId, IInventoryDbContext db, CancellationToken ct)
    {
        var receipt = await db.Set<PurchaseReceipt>().Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == new PurchaseReceiptId(receiptId), ct) ?? throw new KeyNotFoundException("Purchase receipt not found.");
        var receivedAt = DateTimeOffset.UtcNow; receipt.Receive(receivedAt);
        foreach (var line in receipt.Lines) db.Set<StockLedgerEntry>().Add(StockLedgerEntry.Record(line.ProductId, receipt.DestinationLocationId, line.Quantity.Value, StockMovementKind.PurchaseReceipt, receivedAt, receipt.InvoiceNumber));
        // Restocked goods wake anyone waiting for them; the message is written with the movement.
        foreach (var productId in receipt.Lines.Select(line => line.ProductId.Value).Distinct())
            await InventoryOutbox.QueueBackInStockIfWaitingAsync(db, productId, ct);
        await db.SaveChangesAsync(ct);
    }
}
