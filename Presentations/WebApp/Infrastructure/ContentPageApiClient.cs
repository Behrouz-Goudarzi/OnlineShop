using System.Net.Http.Json;

namespace WebApp.Infrastructure;

public sealed class ContentPageApiClient(HttpClient http)
{
    public Task<ContentPageModel?> GetAsync(string slug, CancellationToken ct = default) => http.GetFromJsonAsync<ContentPageModel>($"api/content/pages/{Uri.EscapeDataString(slug)}", ct);
    public Task<ContentPlacementResponse?> GetPlacementAsync(string placement, Guid? productId = null, CancellationToken ct = default) => http.GetFromJsonAsync<ContentPlacementResponse>($"api/content/placements/{Uri.EscapeDataString(placement)}?productId={productId}", ct);
}
public sealed record ContentPageModel(Guid Id, string Title, string Slug, int Kind, string Body, string? Summary, string? CoverImageUrl, string? SeoTitle, string? SeoDescription, int Status, DateTimeOffset? PublishedAt, DateTimeOffset UpdatedAt, int Placement = 1, Guid? ProductId = null, bool IsFeatured = false, int SortOrder = 0);
public sealed record ContentPlacementResponse(IReadOnlyList<ContentPageModel> Items, int TotalCount, int Page, int PageSize);
