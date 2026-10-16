using System.Net.Http.Json;
using OnlineShop.Storefront.Models;

namespace BackOffice.Data;

public sealed class EngagementApiClient(HttpClient http)
{
    public async Task<IReadOnlyList<ProductComment>> GetCommentsAsync(CancellationToken ct = default) => await http.GetFromJsonAsync<IReadOnlyList<ProductComment>>("api/admin/comments", ct) ?? [];
    public async Task ModerateAsync(string id, bool approved, CancellationToken ct = default) { using var response = await http.PutAsJsonAsync($"api/admin/comments/{id}", new ModerateCommentRequest(approved), ct); response.EnsureSuccessStatusCode(); }
}
