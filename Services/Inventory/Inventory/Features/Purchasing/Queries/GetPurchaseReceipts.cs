using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Inventory.Domain.Locations;
using OnlineShop.Services.Inventory.Domain.Purchasing;
using OnlineShop.Services.Inventory.Domain.Purchasing.Entities;
using OnlineShop.Services.Inventory.Domain.Purchasing.Enumerations;
using OnlineShop.Services.Inventory.Domain.Suppliers;
using OnlineShop.Services.Inventory.Persistence;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Inventory.Features.Purchasing.Queries;

internal sealed record PurchaseReceiptItem(
    Guid Id,
    string InvoiceNumber,
    Guid SupplierId,
    string SupplierName,
    Guid LocationId,
    string LocationName,
    string Status,
    string StatusTitle,
    int LineCount,
    decimal Total,
    string Currency,
    DateTimeOffset PurchasedAt,
    DateTimeOffset? ReceivedAt);

/// <summary>Supplier invoices with their receiving state, newest first — the warehouse keeper's work list.</summary>
internal static class GetPurchaseReceipts
{
    internal static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/inventory/purchase-receipts", async (IInventoryDbContext db, string? status, CancellationToken ct) =>
        {
            var query = db.Query<PurchaseReceipt>().AsNoTracking();
            if (!string.IsNullOrWhiteSpace(status)
                && Enumeration.GetAll<PurchaseReceiptStatus>().SingleOrDefault(item => string.Equals(item.Name, status, StringComparison.OrdinalIgnoreCase)) is { } filter)
                query = query.Where(receipt => receipt.Status == filter);

            // Materialise the receipts with their lines, then project in memory: the total is
            // computed from the lines and must not rely on a nested collection projection.
            var receipts = await query
                .Include(receipt => receipt.Lines)
                .OrderByDescending(receipt => receipt.PurchasedAt)
                .Take(200)
                .ToListAsync(ct);

            var suppliers = await db.Query<Supplier>().AsNoTracking().Select(x => new { x.Id, x.Name }).ToListAsync(ct);
            var locations = await db.Query<StockLocation>().AsNoTracking().Select(x => new { x.Id, x.Name }).ToListAsync(ct);
            var supplierNames = suppliers.ToDictionary(x => x.Id.Value, x => x.Name);
            var locationNames = locations.ToDictionary(x => x.Id.Value, x => x.Name);

            return Results.Ok(receipts.Select(receipt => new PurchaseReceiptItem(
                receipt.Id.Value,
                receipt.InvoiceNumber,
                receipt.SupplierId.Value,
                supplierNames.GetValueOrDefault(receipt.SupplierId.Value, "تأمین‌کنندهٔ نامشخص"),
                receipt.DestinationLocationId.Value,
                locationNames.GetValueOrDefault(receipt.DestinationLocationId.Value, "انبار نامشخص"),
                receipt.Status.Name,
                receipt.Status.Title,
                receipt.Lines.Count,
                receipt.Lines.Sum(line => line.Quantity.Value * line.UnitCost.Amount),
                receipt.Lines.FirstOrDefault()?.UnitCost.Currency ?? "IRR",
                receipt.PurchasedAt,
                receipt.ReceivedAt)).ToArray());
        }).WithName("GetPurchaseReceipts");
        return endpoints;
    }
}
