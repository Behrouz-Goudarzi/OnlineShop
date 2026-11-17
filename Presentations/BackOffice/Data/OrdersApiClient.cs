using System.Net.Http.Json;
using System.Text.Json;

namespace BackOffice.Data;

public sealed class OrdersApiClient(HttpClient http)
{
    private const int PageSize = 100;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public async Task<IReadOnlyList<ApiOrder>> GetOrdersAsync(CancellationToken ct = default)
    {
        var orders = new List<ApiOrder>();
        for (var page = 1; ; page++)
        {
            var result = await http.GetFromJsonAsync<ApiOrderPage>($"api/orders?page={page}&pageSize={PageSize}", Json, ct);
            if (result?.Items is null) break;
            orders.AddRange(result.Items);
            if (result.Items.Count < PageSize || orders.Count >= result.TotalCount) break;
        }
        return orders;
    }
    public Task CreateAsync(CreateOrderRequest request, CancellationToken ct = default) =>
        Send(HttpMethod.Post, "api/orders", request, ct, Guid.NewGuid().ToString("N"));
    public Task ChangeStatusAsync(Guid id, int status, CancellationToken ct = default) => Send(HttpMethod.Put, $"api/orders/{id}/status", new { status }, ct);
    private async Task Send(HttpMethod method, string url, object value, CancellationToken ct, string? idempotencyKey = null)
    {
        using var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(value, options: Json) };
        if (idempotencyKey is not null) request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
        using var response = await http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException(await response.Content.ReadAsStringAsync(ct));
    }
}
public sealed record ApiOrder(Guid Id, string CustomerName, DateTimeOffset CreatedAt, string Status, decimal Total, int LineCount);
public sealed record ApiOrderPage(IReadOnlyList<ApiOrder> Items, int Page, int PageSize, int TotalCount);
public sealed record CreateOrderRequest(string CustomerName, Guid PaymentChannelId, IReadOnlyList<CreateOrderLine> Lines, bool Confirm = true);
public sealed record CreateOrderLine(Guid ProductId, decimal Quantity);
