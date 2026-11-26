using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Inventory.Domain.Purchasing;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Inventory.Persistence;

namespace OnlineShop.Services.Inventory.Features.Purchasing.Commands;

/// <summary>Cancels a draft supplier invoice before it is posted to stock.</summary>
internal static class CancelPurchaseReceipt
{
    internal static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/inventory/purchase-receipts/{receiptId:guid}/cancel", async (Guid receiptId, IInventoryDbContext db, CancellationToken ct) =>
        {
            var receipt = await db.Set<PurchaseReceipt>().FirstOrDefaultAsync(x => x.Id == new PurchaseReceiptId(receiptId), ct)
                ?? throw new KeyNotFoundException("Purchase receipt not found.");
            try
            {
                receipt.Cancel();
            }
            catch (InvalidOperationException ex)
            {
                return Results.Problem(ex.Message, statusCode: StatusCodes.Status409Conflict);
            }

            await db.SaveChangesAsync(ct);
            return Results.Ok();
        }).WithName("CancelPurchaseReceipt");
        return endpoints;
    }
}
