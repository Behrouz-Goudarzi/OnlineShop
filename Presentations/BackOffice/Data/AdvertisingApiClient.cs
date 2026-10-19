using System.Net.Http.Json;

namespace BackOffice.Data;

public sealed class AdvertisingApiClient(HttpClient http)
{
    public async Task<IReadOnlyList<AdvertisingCampaign>> GetCampaignsAsync(CancellationToken ct = default) => await http.GetFromJsonAsync<IReadOnlyList<AdvertisingCampaign>>("api/admin/advertising/campaigns", ct) ?? [];
    public async Task<AdvertisingCampaign> CreateAsync(AdvertisingCampaignRequest request, CancellationToken ct = default) => await SendAsync<AdvertisingCampaign>(HttpMethod.Post, "api/admin/advertising/campaigns", request, ct);
    public async Task<AdvertisingCampaign> UpdateAsync(Guid id, AdvertisingCampaignRequest request, CancellationToken ct = default) => await SendAsync<AdvertisingCampaign>(HttpMethod.Put, $"api/admin/advertising/campaigns/{id}", request, ct);
    public Task ActivateAsync(Guid id, CancellationToken ct = default) => SendAsync(HttpMethod.Post, $"api/admin/advertising/campaigns/{id}/activate", null, ct);
    public Task PauseAsync(Guid id, CancellationToken ct = default) => SendAsync(HttpMethod.Post, $"api/admin/advertising/campaigns/{id}/pause", null, ct);
    public Task ArchiveAsync(Guid id, CancellationToken ct = default) => SendAsync(HttpMethod.Post, $"api/admin/advertising/campaigns/{id}/archive", null, ct);
    public Task<AdvertisingPolicy> GetPolicyAsync(CancellationToken ct = default) => http.GetFromJsonAsync<AdvertisingPolicy>("api/admin/advertising/policy", ct)!;
    public async Task<AdvertisingPolicy> UpdatePolicyAsync(AdvertisingPolicy policy, CancellationToken ct = default) => await SendAsync<AdvertisingPolicy>(HttpMethod.Put, "api/admin/advertising/policy", policy, ct);
    private async Task SendAsync(HttpMethod method, string path, object? body, CancellationToken ct) { using var response = body is null ? await http.SendAsync(new HttpRequestMessage(method, path), ct) : await http.PostAsJsonAsync(path, body, ct); response.EnsureSuccessStatusCode(); }
    private async Task<T> SendAsync<T>(HttpMethod method, string path, object body, CancellationToken ct) { using var response = await http.SendAsync(new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) }, ct); response.EnsureSuccessStatusCode(); return (await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct))!; }
}
public sealed record AdvertisingCampaign(Guid Id, string Name, string Title, string? Description, string? ImageUrl, string TargetUrl, int Placement, Guid? ProductId, Guid? ContentPageId, DateTimeOffset StartAt, DateTimeOffset EndAt, int Priority, int MaxImpressions, int MaxClicks, int Impressions, int Clicks, int Status);
public sealed record AdvertisingCampaignRequest(string Name, string Title, string? Description, string? ImageUrl, string TargetUrl, int Placement, Guid? ProductId, Guid? ContentPageId, DateTimeOffset StartAt, DateTimeOffset EndAt, int Priority, int MaxImpressions, int MaxClicks);
public sealed class AdvertisingPolicy
{
    public AdvertisingPolicy() { }
    public AdvertisingPolicy(bool enabled, bool requireDisclosure, int maxAdsPerPlacement, int defaultDurationDays, int frequencyCapHours) => (Enabled, RequireDisclosure, MaxAdsPerPlacement, DefaultDurationDays, FrequencyCapHours) = (enabled, requireDisclosure, maxAdsPerPlacement, defaultDurationDays, frequencyCapHours);
    public bool Enabled { get; set; }
    public bool RequireDisclosure { get; set; }
    public int MaxAdsPerPlacement { get; set; }
    public int DefaultDurationDays { get; set; }
    public int FrequencyCapHours { get; set; }
}
