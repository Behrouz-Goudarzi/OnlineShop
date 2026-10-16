using System.Net.Http.Json;

namespace WebApp.Infrastructure;

public sealed class ContentPageApiClient(HttpClient http)
{
    public Task<ContentPageModel?> GetAsync(string slug, CancellationToken ct = default) => http.GetFromJsonAsync<ContentPageModel>($"api/content/pages/{Uri.EscapeDataString(slug)}", ct);
}
public sealed record ContentPageModel(Guid Id, string Title, string Slug, int Kind, string Body, string? Summary, string? CoverImageUrl, string? SeoTitle, string? SeoDescription, int Status, DateTimeOffset? PublishedAt, DateTimeOffset UpdatedAt);
