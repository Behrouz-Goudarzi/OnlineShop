namespace OnlineShop.Storefront.Application.State;

public sealed class AuthSession
{
    public string? AccessToken { get; private set; }
    public string? RefreshToken { get; private set; }
    public DateTimeOffset? ExpiresAt { get; private set; }
    public bool IsAuthenticated => !string.IsNullOrWhiteSpace(AccessToken);
    public bool IsExpired => ExpiresAt is { } expiresAt && expiresAt <= DateTimeOffset.UtcNow;
    public bool NeedsRenewal(TimeSpan margin) => IsAuthenticated && !string.IsNullOrWhiteSpace(RefreshToken)
        && ExpiresAt is { } expiresAt && expiresAt - DateTimeOffset.UtcNow <= margin;
    public event Action? Changed;
    public void Set(string accessToken, string refreshToken) => Set(accessToken, refreshToken, null);
    public void Set(string accessToken, string refreshToken, DateTimeOffset? expiresAt)
    {
        AccessToken = accessToken;
        RefreshToken = refreshToken;
        ExpiresAt = expiresAt;
        Changed?.Invoke();
    }
    public void Clear() { AccessToken = null; RefreshToken = null; ExpiresAt = null; Changed?.Invoke(); }
}
