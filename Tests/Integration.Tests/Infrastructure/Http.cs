using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace OnlineShop.Integration.Tests.Infrastructure;

/// <summary>Small request helpers so every probe reads the same way and a failure says what happened.</summary>
public static class Http
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static Task<HttpResponseMessage> PostJsonAsync(this Session session, string path, object body,
        string? idempotencyKey = null) =>
        session.SendAsync(HttpMethod.Post, path, JsonContent.Create(body, options: Json), idempotencyKey);

    public static Task<HttpResponseMessage> PutJsonAsync(this Session session, string path, object body,
        string? idempotencyKey = null) =>
        session.SendAsync(HttpMethod.Put, path, JsonContent.Create(body, options: Json), idempotencyKey);

    public static Task<HttpResponseMessage> PatchJsonAsync(this Session session, string path, object body,
        string? idempotencyKey = null) =>
        session.SendAsync(HttpMethod.Patch, path, JsonContent.Create(body, options: Json), idempotencyKey);

    public static Task<HttpResponseMessage> GetAsync(this Session session, string path,
        string? idempotencyKey = null) =>
        session.SendAsync(HttpMethod.Get, path, null, idempotencyKey);

    public static Task<HttpResponseMessage> DeleteAsync(this Session session, string path,
        string? idempotencyKey = null) =>
        session.SendAsync(HttpMethod.Delete, path, null, idempotencyKey);

    public static async Task<HttpResponseMessage> SendAsync(this Session session, HttpMethod method, string path,
        HttpContent? content = null, string? idempotencyKey = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
            request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
        return await session.Client.SendAsync(request);
    }

    public static async Task<T?> ReadAsync<T>(this HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<T>(body, Json);
    }

    /// <summary>
    /// Asserts the status and, on failure, reports the response body — a bare "expected 200 but got
    /// 409" hides the server's own explanation and turns every red test into a debugging session.
    /// </summary>
    public static async Task<HttpResponseMessage> ExpectAsync(this HttpResponseMessage response,
        HttpStatusCode expected, string what)
    {
        if (response.StatusCode != expected)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.Fail($"{what}: expected {(int)expected} {expected}, got {(int)response.StatusCode} " +
                        $"{response.StatusCode}. Body: {Truncate(body)}");
        }

        return response;
    }

    public static async Task<HttpResponseMessage> ExpectOneOfAsync(this HttpResponseMessage response,
        string what, params HttpStatusCode[] expected)
    {
        if (!expected.Contains(response.StatusCode))
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.Fail($"{what}: expected one of [{string.Join(", ", expected.Select(code => (int)code))}], " +
                        $"got {(int)response.StatusCode} {response.StatusCode}. Body: {Truncate(body)}");
        }

        return response;
    }

    /// <summary>The stable machine-readable code a client switches on (Round 2 WP2).</summary>
    public static async Task<string?> ProblemCodeAsync(this HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(body)) return null;
        try
        {
            using var document = JsonDocument.Parse(body);
            return document.RootElement.ValueKind == JsonValueKind.Object
                   && document.RootElement.TryGetProperty("code", out var code)
                ? code.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static async Task<JsonElement> JsonAsync(this HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<JsonElement>(body, Json);
    }

    private static string Truncate(string value) =>
        value.Length <= 600 ? value : value[..600] + "...";
}
