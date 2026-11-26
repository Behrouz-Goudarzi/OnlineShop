using System.Net.Http.Json;
using System.Text.Json;

namespace BackOffice.Data;

/// <summary>Reads the API problem response so the admin sees the real reason instead of raw JSON.</summary>
internal static class ApiErrors
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    internal static async Task<string> ReadAsync(HttpResponseMessage response, CancellationToken ct = default)
    {
        var body = await response.Content.ReadAsStringAsync(ct);
        if (string.IsNullOrWhiteSpace(body))
            return $"درخواست با کد {(int)response.StatusCode} رد شد.";

        try
        {
            var problem = JsonSerializer.Deserialize<ProblemBody>(body, Json);
            if (problem?.Errors is { Count: > 0 } errors)
            {
                var messages = errors.SelectMany(item => item.Value ?? []).Where(item => !string.IsNullOrWhiteSpace(item)).ToArray();
                if (messages.Length > 0) return string.Join(" | ", messages);
            }

            if (!string.IsNullOrWhiteSpace(problem?.Detail)) return problem.Detail;
            if (!string.IsNullOrWhiteSpace(problem?.Title)) return problem.Title;
        }
        catch (JsonException)
        {
            // Not a problem payload; fall through to the raw body.
        }

        return body;
    }

    private sealed record ProblemBody(string? Title, string? Detail, Dictionary<string, string[]?>? Errors);
}
