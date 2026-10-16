using System.Net.Http.Json;
using System.Text.Json;

namespace BackOffice.Data;

public sealed class OrdersApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public async Task<IReadOnlyList<ApiOrder>> GetOrdersAsync(CancellationToken ct = default) => await http.GetFromJsonAsync<IReadOnlyList<ApiOrder>>("api/orders", Json, ct) ?? [];
    public Task CreateAsync(CreateOrderRequest request, CancellationToken ct = default) => Send(HttpMethod.Post, "api/orders", request, ct);
    public Task ChangeStatusAsync(Guid id, int status, CancellationToken ct = default) => Send(HttpMethod.Put, $"api/orders/{id}/status", new { status }, ct);
    private async Task Send(HttpMethod method, string url, object value, CancellationToken ct) { using var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(value, options: Json) }; using var response = await http.SendAsync(request, ct); if (!response.IsSuccessStatusCode) throw new InvalidOperationException(await response.Content.ReadAsStringAsync(ct)); }
}
public sealed record ApiOrder(Guid Id, string CustomerName, DateTimeOffset CreatedAt, string Status, decimal Total, int LineCount);
public sealed record CreateOrderRequest(string CustomerName, Guid PaymentChannelId, IReadOnlyList<CreateOrderLine> Lines, bool Confirm = true);
public sealed record CreateOrderLine(Guid ProductId, string ProductName, decimal UnitPrice, decimal Quantity);
