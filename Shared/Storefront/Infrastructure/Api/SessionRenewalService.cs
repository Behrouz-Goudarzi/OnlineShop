using System.Net;
using System.Net.Http.Json;
using OnlineShop.Storefront.Application.State;

namespace OnlineShop.Storefront.Infrastructure.Api;

public sealed class SessionRenewalService(IHttpClientFactory factory, AuthSession session)
{
    public const string ClientName = "auth-renewal";
    public static readonly TimeSpan RenewalMargin = TimeSpan.FromSeconds(60);

    private readonly SemaphoreSlim gate = new(1, 1);

    public async Task<bool> RenewAsync(CancellationToken ct = default)
    {
        await gate.WaitAsync(ct);
        try
        {
            if (!session.NeedsRenewal(RenewalMargin)) return session.IsAuthenticated;
            var refreshToken = session.RefreshToken;
            if (string.IsNullOrWhiteSpace(refreshToken)) return false;

            var http = factory.CreateClient(ClientName);
            using var response = await http.PostAsJsonAsync("api/auth/refresh", new { refreshToken }, ct);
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
}
