using System.Net.Http.Json;
using System.Text.Json;

namespace BackOffice.Data;

public sealed class StoriesApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<AdminStory>> GetStoriesAsync(CancellationToken ct = default) =>
        await http.GetFromJsonAsync<IReadOnlyList<AdminStory>>("api/admin/stories", Json, ct) ?? [];

    public Task<AdminStory> CreateAsync(AdminStoryRequest request, CancellationToken ct = default) =>
        SendAsync<AdminStory>(HttpMethod.Post, "api/admin/stories", request, ct);

    public Task<AdminStory> UpdateAsync(Guid id, AdminStoryRequest request, CancellationToken ct = default) =>
        SendAsync<AdminStory>(HttpMethod.Put, $"api/admin/stories/{id}", request, ct);

    public Task<AdminStory> PublishAsync(Guid id, CancellationToken ct = default) =>
        SendAsync<AdminStory>(HttpMethod.Post, $"api/admin/stories/{id}/publish", null, ct);

    public Task<AdminStory> ArchiveAsync(Guid id, CancellationToken ct = default) =>
        SendAsync<AdminStory>(HttpMethod.Post, $"api/admin/stories/{id}/archive", null, ct);

    private async Task<T> SendAsync<T>(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null) request.Content = JsonContent.Create(body, options: Json);
        using var response = await http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(await ApiErrors.ReadAsync(response, ct));
        return await response.Content.ReadFromJsonAsync<T>(Json, ct)
            ?? throw new InvalidOperationException("پاسخ سرور برای استوری نامعتبر است.");
    }
}

public sealed record AdminStorySlide(Guid Id, string Kind, string MediaUrl, string? Caption, int DurationSeconds, int SortOrder);
public sealed record AdminStory(Guid Id, string Slug, string Title, string? Summary, string? CoverImageUrl, string? MusicUrl, string Status, string StatusTitle,
    int SortOrder, IReadOnlyList<AdminStorySlide> Slides, IReadOnlyList<Guid> ProductIds);
public sealed record AdminStorySlideRequest(string Kind, string MediaUrl, string? Caption, int DurationSeconds);
public sealed record AdminStoryRequest(string Title, string Slug, string? Summary, string? CoverImageUrl, string? MusicUrl, int SortOrder,
    IReadOnlyList<AdminStorySlideRequest> Slides, IReadOnlyList<Guid> ProductIds);
