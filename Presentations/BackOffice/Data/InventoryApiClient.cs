using System.Net.Http.Json;
using System.Text.Json;

namespace BackOffice.Data;

public sealed class InventoryApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public async Task<IReadOnlyList<InventoryLocation>> GetLocationsAsync(CancellationToken ct = default) => await http.GetFromJsonAsync<IReadOnlyList<InventoryLocation>>("api/inventory/locations", Json, ct) ?? [];
    public async Task<IReadOnlyList<InventorySupplier>> GetSuppliersAsync(CancellationToken ct = default) => await http.GetFromJsonAsync<IReadOnlyList<InventorySupplier>>("api/inventory/suppliers", Json, ct) ?? [];
    public async Task<IReadOnlyList<InventoryBalance>> GetBalancesAsync(CancellationToken ct = default) => await http.GetFromJsonAsync<IReadOnlyList<InventoryBalance>>("api/inventory/balances", Json, ct) ?? [];
    public async Task<IReadOnlyList<InventoryLedgerItem>> GetLedgerAsync(CancellationToken ct = default) => await http.GetFromJsonAsync<IReadOnlyList<InventoryLedgerItem>>("api/inventory/ledger", Json, ct) ?? [];
    public async Task<IReadOnlyList<InventoryAvailability>> GetAvailabilityAsync(IEnumerable<Guid> productIds, CancellationToken ct = default)
    {
        var ids = productIds.Distinct().ToArray();
        if (ids.Length == 0) return [];
        return await http.GetFromJsonAsync<IReadOnlyList<InventoryAvailability>>(
            $"api/inventory/availability?productIds={string.Join(',', ids)}", Json, ct) ?? [];
    }
    public Task AdjustStockAsync(AdjustInventoryStock request, CancellationToken ct = default) => Send(HttpMethod.Post, "api/inventory/adjustments", request, ct);
    public Task CreateLocationAsync(CreateInventoryLocation request, CancellationToken ct = default) => Send(HttpMethod.Post, "api/inventory/locations", request, ct);
    public Task CreateSupplierAsync(CreateInventorySupplier request, CancellationToken ct = default) => Send(HttpMethod.Post, "api/inventory/suppliers", request, ct);
    public async Task<Guid> CreateReceiptAsync(CreateInventoryReceipt request, CancellationToken ct = default) { using var message = new HttpRequestMessage(HttpMethod.Post, "api/inventory/purchase-receipts") { Content = JsonContent.Create(request, options: Json) }; using var response = await http.SendAsync(message, ct); response.EnsureSuccessStatusCode(); var result = await response.Content.ReadFromJsonAsync<IdResponse>(Json, ct); return result?.Value ?? throw new InvalidOperationException("شناسهٔ رسید از سرور دریافت نشد."); }
    public Task AddReceiptLineAsync(Guid receiptId, AddInventoryReceiptLine request, CancellationToken ct = default) => Send(HttpMethod.Post, $"api/inventory/purchase-receipts/{receiptId}/lines", request, ct);
    public Task ReceiveReceiptAsync(Guid receiptId, CancellationToken ct = default) => Send(HttpMethod.Post, $"api/inventory/purchase-receipts/{receiptId}/receive", null, ct);
    public Task CancelReceiptAsync(Guid receiptId, CancellationToken ct = default) => Send(HttpMethod.Post, $"api/inventory/purchase-receipts/{receiptId}/cancel", null, ct);
    public async Task<IReadOnlyList<InventoryPurchaseReceipt>> GetReceiptsAsync(string? status = null, CancellationToken ct = default)
        => await http.GetFromJsonAsync<IReadOnlyList<InventoryPurchaseReceipt>>(
            "api/inventory/purchase-receipts" + (string.IsNullOrWhiteSpace(status) ? "" : $"?status={Uri.EscapeDataString(status)}"), Json, ct) ?? [];
    private async Task Send(HttpMethod method, string url, object? value, CancellationToken ct) { using var request = new HttpRequestMessage(method, url); if (value is not null) request.Content = JsonContent.Create(value, options: Json); using var response = await http.SendAsync(request, ct); if (!response.IsSuccessStatusCode) throw new InvalidOperationException(await response.Content.ReadAsStringAsync(ct)); }
    private sealed record IdResponse(Guid Value);
}
public sealed record InventoryLocation(Guid Id, string Name, string Kind, string KindTitle, string? Address, bool IsActive);
public sealed record InventorySupplier(Guid Id, string Name, string Kind, string KindTitle, string? Phone, string? Notes, bool IsActive);
public sealed record InventoryBalance(Guid ProductId, Guid LocationId, decimal Quantity);
public sealed record InventoryLedgerItem(Guid Id, Guid ProductId, Guid LocationId, decimal SignedQuantity, string Kind, DateTimeOffset OccurredAt, string Reference);
public sealed record InventoryAvailability(Guid ProductId, decimal OnHand, decimal Reserved, decimal Available);
public sealed record AdjustInventoryStock(Guid ProductId, Guid LocationId, decimal Quantity, string Reason);
public sealed record CreateInventoryLocation(string Name, string Kind, string? Address = null);
public sealed record CreateInventorySupplier(string Name, string Kind, string? Phone = null, string? Notes = null);
public sealed record CreateInventoryReceipt(Guid SupplierId, Guid DestinationLocationId, string InvoiceNumber, DateTimeOffset PurchasedAt);
public sealed record AddInventoryReceiptLine(Guid ProductId, decimal Quantity, decimal UnitCost, string Currency);
public sealed record InventoryPurchaseReceipt(Guid Id, string InvoiceNumber, Guid SupplierId, string SupplierName, Guid LocationId,
    string LocationName, string Status, string StatusTitle, int LineCount, decimal Total, string Currency,
    DateTimeOffset PurchasedAt, DateTimeOffset? ReceivedAt);
