using System.Net.Http.Json;

namespace BackOffice.Data;

public sealed class ContentApiClient(HttpClient http)
{
    public async Task<IReadOnlyList<ContentPageModel>> GetPagesAsync(CancellationToken ct = default) => await http.GetFromJsonAsync<IReadOnlyList<ContentPageModel>>("api/admin/content/pages", ct) ?? [];
    public async Task<ContentPageModel> CreateAsync(ContentPageRequest request, CancellationToken ct = default) { using var response = await http.PostAsJsonAsync("api/admin/content/pages", request, ct); response.EnsureSuccessStatusCode(); return (await response.Content.ReadFromJsonAsync<ContentPageModel>(cancellationToken: ct))!; }
    public async Task<ContentPageModel> UpdateAsync(Guid id, ContentPageRequest request, CancellationToken ct = default) { using var response = await http.PutAsJsonAsync($"api/admin/content/pages/{id}", request, ct); response.EnsureSuccessStatusCode(); return (await response.Content.ReadFromJsonAsync<ContentPageModel>(cancellationToken: ct))!; }
    public async Task PublishAsync(Guid id, CancellationToken ct = default) { using var response = await http.PostAsync($"api/admin/content/pages/{id}/publish", null, ct); response.EnsureSuccessStatusCode(); }
}
public sealed record ContentPageModel(Guid Id, string Title, string Slug, int Kind, string Body, string? Summary, string? CoverImageUrl, string? SeoTitle, string? SeoDescription, int Status, DateTimeOffset? PublishedAt, DateTimeOffset UpdatedAt, int Placement = 1, Guid? ProductId = null, bool IsFeatured = false, int SortOrder = 0);
public sealed record ContentPageRequest(string Title, string Slug, int Kind, string Body, string? Summary, string? CoverImageUrl, string? SeoTitle, string? SeoDescription, int Placement = 1, int SortOrder = 0);
