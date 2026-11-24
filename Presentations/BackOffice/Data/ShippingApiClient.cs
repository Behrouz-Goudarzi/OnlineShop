using System.Net.Http.Json;

namespace BackOffice.Data;

public sealed class ShippingApiClient(HttpClient http)
{
    public async Task<IReadOnlyList<ShippingMethodAdmin>> GetMethodsAsync(CancellationToken ct = default) => await http.GetFromJsonAsync<IReadOnlyList<ShippingMethodAdmin>>("api/admin/shipping/methods", ct) ?? [];
    public async Task<IReadOnlyList<ShippingZoneAdmin>> GetZonesAsync(CancellationToken ct = default) => await http.GetFromJsonAsync<IReadOnlyList<ShippingZoneAdmin>>("api/admin/shipping/zones", ct) ?? [];
    public async Task<IReadOnlyList<ShippingSlotAdmin>> GetSlotsAsync(CancellationToken ct = default) => await http.GetFromJsonAsync<IReadOnlyList<ShippingSlotAdmin>>("api/admin/shipping/slots", ct) ?? [];
    public async Task<IReadOnlyList<Guid>> GetZoneMethodIdsAsync(Guid zoneId, CancellationToken ct = default) => await http.GetFromJsonAsync<IReadOnlyList<Guid>>($"api/admin/shipping/zones/{zoneId}/methods", ct) ?? [];
    public Task<ShippingMethodAdmin> CreateMethodAsync(ShippingMethodRequestAdmin request, CancellationToken ct = default) => SendAsync<ShippingMethodAdmin>(HttpMethod.Post, "api/admin/shipping/methods", request, ct);
    public Task<ShippingMethodAdmin> UpdateMethodAsync(Guid id, ShippingMethodRequestAdmin request, CancellationToken ct = default) => SendAsync<ShippingMethodAdmin>(HttpMethod.Put, $"api/admin/shipping/methods/{id}", request, ct);
    public Task<ShippingZoneAdmin> CreateZoneAsync(ShippingZoneRequestAdmin request, CancellationToken ct = default) => SendAsync<ShippingZoneAdmin>(HttpMethod.Post, "api/admin/shipping/zones", request, ct);
    public Task<ShippingZoneAdmin> UpdateZoneAsync(Guid id, ShippingZoneRequestAdmin request, CancellationToken ct = default) => SendAsync<ShippingZoneAdmin>(HttpMethod.Put, $"api/admin/shipping/zones/{id}", request, ct);
    public Task<ShippingSlotAdmin> CreateSlotAsync(ShippingSlotRequestAdmin request, CancellationToken ct = default) => SendAsync<ShippingSlotAdmin>(HttpMethod.Post, "api/admin/shipping/slots", request, ct);
    public Task<ShippingSlotAdmin> UpdateSlotAsync(Guid id, ShippingSlotRequestAdmin request, CancellationToken ct = default) => SendAsync<ShippingSlotAdmin>(HttpMethod.Put, $"api/admin/shipping/slots/{id}", request, ct);
    public Task SetZoneMethodsAsync(Guid zoneId, IReadOnlyList<Guid> methodIds, CancellationToken ct = default) => SendAsync(HttpMethod.Put, $"api/admin/shipping/zones/{zoneId}/methods", new { methodIds }, ct);
    public Task ActivateAsync(string resource, Guid id, CancellationToken ct = default) => SendAsync(HttpMethod.Post, $"api/admin/shipping/{resource}/{id}/activate", null, ct);
    public Task DeactivateAsync(string resource, Guid id, CancellationToken ct = default) => SendAsync(HttpMethod.Post, $"api/admin/shipping/{resource}/{id}/deactivate", null, ct);
    public Task DeleteAsync(string resource, Guid id, CancellationToken ct = default) => SendAsync(HttpMethod.Delete, $"api/admin/shipping/{resource}/{id}", null, ct);
    private async Task SendAsync(HttpMethod method, string path, object? body, CancellationToken ct) { using var request = new HttpRequestMessage(method, path); if (body is not null) request.Content = JsonContent.Create(body); using var response = await http.SendAsync(request, ct); response.EnsureSuccessStatusCode(); }
    private async Task<T> SendAsync<T>(HttpMethod method, string path, object body, CancellationToken ct) { using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) }; using var response = await http.SendAsync(request, ct); response.EnsureSuccessStatusCode(); return (await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct))!; }
}
public sealed record ShippingMethodAdmin(Guid Id, string Name, string Code, string? Description, int DeliveryType, decimal BaseFee, decimal? FreeOverAmount, int EstimatedDays, bool Active, int SortOrder);
public sealed record ShippingZoneAdmin(Guid Id, string Name, string Code, string? Province, string? City, bool Active);
public sealed record ShippingSlotAdmin(Guid Id, string Name, int? DayOfWeek, TimeSpan StartTime, TimeSpan EndTime, int Capacity, Guid? ZoneId, Guid? MethodId, bool Active);
public sealed record ShippingMethodRequestAdmin(string Name, string Code, string? Description, int DeliveryType, decimal BaseFee, decimal? FreeOverAmount, int EstimatedDays, int SortOrder);
public sealed record ShippingZoneRequestAdmin(string Name, string Code, string? Province, string? City);
public sealed record ShippingSlotRequestAdmin(string Name, int? DayOfWeek, TimeSpan StartTime, TimeSpan EndTime, int Capacity, Guid? ZoneId = null, Guid? MethodId = null);
