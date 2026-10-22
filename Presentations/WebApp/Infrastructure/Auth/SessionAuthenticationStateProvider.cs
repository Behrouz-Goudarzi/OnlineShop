using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;
using OnlineShop.Storefront.Application.State;
using OnlineShop.Storefront.Infrastructure.Api;

namespace WebApp.Infrastructure.Auth;

public sealed class SessionAuthenticationStateProvider : AuthenticationStateProvider, IDisposable
{
    private readonly AuthSession session;
    private readonly SessionRenewalService renewal;

    public SessionAuthenticationStateProvider(AuthSession session, SessionRenewalService renewal)
    {
        this.session = session;
        this.renewal = renewal;
        session.Changed += OnSessionChanged;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        if (session.NeedsRenewal(SessionRenewalService.RenewalMargin))
        {
            try { await renewal.RenewAsync(); }
            catch (HttpRequestException) { }
        }
        return new AuthenticationState(CreatePrincipal());
    }

    public void Dispose() => session.Changed -= OnSessionChanged;

    private void OnSessionChanged() => NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());

    private ClaimsPrincipal CreatePrincipal()
    {
        if (!session.IsAuthenticated || session.IsExpired || session.AccessToken is not { } accessToken) return new ClaimsPrincipal(new ClaimsIdentity());
        var claims = ReadJwtClaims(accessToken);
        return claims.Count == 0 ? new ClaimsPrincipal(new ClaimsIdentity()) : new ClaimsPrincipal(new ClaimsIdentity(claims, "jwt", ClaimTypes.Name, ClaimTypes.Role));
    }

    private static List<Claim> ReadJwtClaims(string jwt)
    {
        var claims = new List<Claim>();
        var parts = jwt.Split('.');
        if (parts.Length < 2) return claims;
        try
        {
            var base64 = parts[1].Replace('-', '+').Replace('_', '/');
            base64 = base64.PadRight(base64.Length + (4 - base64.Length % 4) % 4, '=');
            using var document = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(base64)));
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (property.Value.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in property.Value.EnumerateArray()) claims.Add(new Claim(property.Name, item.ToString()));
                }
                else claims.Add(new Claim(property.Name, property.Value.ToString()));
            }
        }
        catch (Exception ex) when (ex is FormatException or JsonException)
        {
            claims.Clear();
        }
        return claims;
    }
}
