using System.Net.Http.Json;
using OnlineShop.Storefront.Models;

namespace BackOffice.Data;

public sealed class EngagementApiClient(HttpClient http)
{
    public async Task<IReadOnlyList<ProductComment>> GetCommentsAsync(CancellationToken ct = default) => await http.GetFromJsonAsync<IReadOnlyList<ProductComment>>("api/admin/comments", ct) ?? [];
    public async Task ModerateAsync(string id, bool approved, CancellationToken ct = default) { using var response = await http.PutAsJsonAsync($"api/admin/comments/{id}", new ModerateCommentRequest(approved), ct); response.EnsureSuccessStatusCode(); }
    public async Task<IReadOnlyList<ContactMessage>> GetContactMessagesAsync(CancellationToken ct = default) => await http.GetFromJsonAsync<IReadOnlyList<ContactMessage>>("api/admin/contact/messages", ct) ?? [];
    public async Task SetContactMessageHandledAsync(string id, bool handled, CancellationToken ct = default) { using var response = await http.PutAsJsonAsync($"api/admin/contact/messages/{id}", new HandleContactMessageRequest(handled), ct); response.EnsureSuccessStatusCode(); }
}

public sealed record HandleContactMessageRequest(bool Handled);

public sealed record ContactMessage(Guid Id, string Name, string? Phone, string? Email, string? Subject, string Text, bool IsHandled, DateTimeOffset CreatedAt);
