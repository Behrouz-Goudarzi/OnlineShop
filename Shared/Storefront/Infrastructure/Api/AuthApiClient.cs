using System.Net.Http.Json;
using OnlineShop.Storefront.Application.State;
namespace OnlineShop.Storefront.Infrastructure.Api;
public sealed class AuthApiClient(HttpClient http, AuthSession session, SessionRenewalService renewal)
{
    public async Task<bool> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        var response = await http.PostAsJsonAsync("api/auth/login", new { email = email.Trim(), password }, ct);
        if (!response.IsSuccessStatusCode) return false;
        var token = await response.Content.ReadFromJsonAsync<AuthTokenResponse>(cancellationToken: ct);
        if (token is null) return false;
        session.Set(token.AccessToken, token.RefreshToken, token.ExpiresAt); return true;
    }
    public async Task<string?> RequestOtpAsync(string email, CancellationToken ct = default)
    {
        using var response = await http.PostAsJsonAsync("api/auth/otp/request", new { email = email.Trim() }, ct);
        if (!response.IsSuccessStatusCode) return null;
        var result = await response.Content.ReadFromJsonAsync<OtpResponse>(cancellationToken: ct);
        return result?.DevelopmentCode;
    }
    public async Task<bool> LoginWithOtpAsync(string email, string code, CancellationToken ct = default)
    {
        using var response = await http.PostAsJsonAsync("api/auth/otp/verify", new { email = email.Trim(), code = code.Trim() }, ct);
        if (!response.IsSuccessStatusCode) return false;
        var token = await response.Content.ReadFromJsonAsync<AuthTokenResponse>(cancellationToken: ct);
        if (token is null) return false;
        session.Set(token.AccessToken, token.RefreshToken, token.ExpiresAt); return true;
    }
    public async Task<bool> UpdateProfileAsync(string displayName, CancellationToken ct = default)
    {
        using var response = await http.PutAsJsonAsync("api/auth/me", new { displayName }, ct);
        return response.IsSuccessStatusCode;
    }
    public async Task<bool> ChangePasswordAsync(string currentPassword, string newPassword, CancellationToken ct = default)
    {
        using var response = await http.PostAsJsonAsync("api/auth/change-password", new { currentPassword, newPassword }, ct);
        return response.IsSuccessStatusCode;
    }
    /// <summary>Clears the local session and revokes the refresh token on the server.</summary>
    public Task LogoutAsync(CancellationToken ct = default) => renewal.SignOutAsync(ct);
    public void Logout() => session.Clear();
    private sealed record OtpResponse(string Message, string? DevelopmentCode);
}

internal sealed record AuthTokenResponse(string AccessToken, string RefreshToken, DateTimeOffset ExpiresAt);
