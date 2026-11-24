using System.Net;
using System.Net.Http.Json;
using OnlineShop.Storefront.Application.State;

namespace OnlineShop.Storefront.Infrastructure.Api;

public sealed class SessionRenewalService(IHttpClientFactory factory, AuthSession session)
{
    public const string ClientName = "auth-renewal";
    public static readonly TimeSpan RenewalMargin = TimeSpan.FromSeconds(60);

    private readonly SemaphoreSlim gate = new(1, 1);

    /// <summary>
    /// Rehydrates the session after a page reload: reads the stored refresh token and trades it for
    /// a new access token. Safe to call on every start; it does nothing when the user is signed in.
    /// </summary>
    public async Task<bool> InitializeAsync(CancellationToken ct = default)
    {
        if (session.IsAuthenticated) return true;

        var persisted = await session.ReadPersistedAsync(ct);
        if (persisted is null) return false;
        if (persisted.ExpiresAt is { } expiresAt && expiresAt <= DateTimeOffset.UtcNow)
        {
            session.Clear();
            return false;
        }

        session.RestoreRefreshToken(persisted.RefreshToken, persisted.ExpiresAt);
        return await RenewAsync(true, ct);
    }

    public Task<bool> RenewAsync(CancellationToken ct = default) => RenewAsync(false, ct);

    public async Task<bool> RenewAsync(bool force, CancellationToken ct = default)
    {
        await gate.WaitAsync(ct);
        try
        {
            if (!force && !session.NeedsRenewal(RenewalMargin)) return session.IsAuthenticated;
            var refreshToken = session.RefreshToken;
            if (string.IsNullOrWhiteSpace(refreshToken)) return false;

            var http = factory.CreateClient(ClientName);
            HttpResponseMessage response;
            try
            {
                response = await http.PostAsJsonAsync("api/auth/refresh", new { refreshToken }, ct);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
            {
                // The API is unreachable right now. Keep the stored refresh token so a reload can
                // try again instead of silently signing the user out.
                return false;
            }

            using var refreshResponse = response;
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest)
            {
                session.Clear();
                return false;
            }
            if (!response.IsSuccessStatusCode) return false;

            var token = await response.Content.ReadFromJsonAsync<AuthTokenResponse>(ct);
            if (token is null)
            {
                session.Clear();
                return false;
            }
            session.Set(token.AccessToken, token.RefreshToken, token.ExpiresAt);
            return true;
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>
    /// Signs the user out locally and revokes the refresh token on the server so a copied value
    /// cannot be replayed after logout.
    /// </summary>
    public async Task SignOutAsync(CancellationToken ct = default)
    {
        var refreshToken = session.RefreshToken;
        session.Clear();
        if (string.IsNullOrWhiteSpace(refreshToken)) return;

        try
        {
            var http = factory.CreateClient(ClientName);
            using var response = await http.PostAsJsonAsync("api/auth/logout", new { refreshToken }, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // The token expires on its own; a failed revoke must not block the local sign out.
        }
    }
}
