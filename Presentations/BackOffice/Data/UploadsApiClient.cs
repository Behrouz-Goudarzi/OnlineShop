using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Forms;

namespace BackOffice.Data;

/// <summary>Uploads an admin-selected image to the API and returns the stored absolute URL.</summary>
public sealed class UploadsApiClient(HttpClient http)
{
    private const long MaxUploadBytes = 5 * 1024 * 1024;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<UploadedImage> UploadImageAsync(IBrowserFile file, CancellationToken ct = default)
    {
        await using var stream = file.OpenReadStream(MaxUploadBytes, ct);
        using var content = new MultipartFormDataContent();
        using var part = new StreamContent(stream);
        part.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
        content.Add(part, "file", file.Name);

        using var response = await http.PostAsync("api/admin/uploads/images", content, ct);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(await ReadErrorAsync(response, ct));

        return await response.Content.ReadFromJsonAsync<UploadedImage>(Json, ct)
            ?? throw new InvalidOperationException("پاسخ سرور برای بارگذاری تصویر نامعتبر است.");
    }

    /// <summary>Uploads a story clip (MP4/WebM, up to 50 MB) and returns the stored absolute URL.</summary>
    public async Task<UploadedImage> UploadMediaAsync(IBrowserFile file, CancellationToken ct = default)
    {
        const long maxUploadBytes = 50 * 1024 * 1024;
        await using var stream = file.OpenReadStream(maxUploadBytes, ct);
        using var content = new MultipartFormDataContent();
        using var part = new StreamContent(stream);
        part.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
        content.Add(part, "file", file.Name);

        using var response = await http.PostAsync("api/admin/uploads/media", content, ct);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(await ReadErrorAsync(response, ct));

        return await response.Content.ReadFromJsonAsync<UploadedImage>(Json, ct)
            ?? throw new InvalidOperationException("پاسخ سرور برای بارگذاری ویدئو نامعتبر است.");
    }

    /// <summary>Uploads a background track (MP3/M4A, up to 10 MB) and returns the stored absolute URL.</summary>
    public async Task<UploadedImage> UploadAudioAsync(IBrowserFile file, CancellationToken ct = default)
    {
        const long maxUploadBytes = 10 * 1024 * 1024;
        var contentType = file.ContentType switch
        {
            "audio/mp3" => "audio/mpeg",
            "audio/x-m4a" or "audio/m4a" => "audio/mp4",
            _ => file.ContentType
        };

        await using var stream = file.OpenReadStream(maxUploadBytes, ct);
        using var content = new MultipartFormDataContent();
        using var part = new StreamContent(stream);
        part.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        content.Add(part, "file", file.Name);

        using var response = await http.PostAsync("api/admin/uploads/media", content, ct);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(await ReadErrorAsync(response, ct));

        return await response.Content.ReadFromJsonAsync<UploadedImage>(Json, ct)
            ?? throw new InvalidOperationException("پاسخ سرور برای بارگذاری موسیقی نامعتبر است.");
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var body = await response.Content.ReadAsStringAsync(ct);
        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.TryGetProperty("detail", out var detail) && detail.GetString() is { Length: > 0 } text)
                return text;
            if (document.RootElement.TryGetProperty("title", out var title) && title.GetString() is { Length: > 0 } titleText)
                return titleText;
        }
        catch (JsonException) { }

        return string.IsNullOrWhiteSpace(body)
            ? $"بارگذاری تصویر ناموفق بود (کد {(int)response.StatusCode})."
            : body;
    }
}

public sealed record UploadedImage(string Url, string FileName, long Size);
