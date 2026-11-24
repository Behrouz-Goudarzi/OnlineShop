namespace OnlineShop.Storefront.Application.State;

public sealed class AuthSession
{
    private readonly ITokenStorage? storage;

    public AuthSession() { }
    public AuthSession(ITokenStorage storage) => this.storage = storage;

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
        Persist();
    }

    /// <summary>
    /// Puts back only the refresh token read from storage. The session stays unauthenticated until
    /// the renewal service exchanges it for a fresh access token.
    /// </summary>
    public void RestoreRefreshToken(string refreshToken, DateTimeOffset? expiresAt)
    {
        RefreshToken = refreshToken;
        ExpiresAt = expiresAt;
    }

    public async Task<PersistedSession?> ReadPersistedAsync(CancellationToken cancellationToken = default)
        => storage is null ? null : await storage.ReadAsync(cancellationToken);

    public void Clear()
    {
        AccessToken = null;
        RefreshToken = null;
        ExpiresAt = null;
        Changed?.Invoke();
        Persist();
    }

    private void Persist()
    {
        if (storage is null) return;
        var snapshot = string.IsNullOrWhiteSpace(RefreshToken) ? null : new PersistedSession(RefreshToken, ExpiresAt);
        _ = PersistAsync(storage, snapshot);
    }

    private static async Task PersistAsync(ITokenStorage target, PersistedSession? snapshot)
    {
        try
        {
            if (snapshot is null) await target.ClearAsync();
            else await target.WriteAsync(snapshot);
        }
        catch (Exception ex) when (ex is Microsoft.JSInterop.JSException or InvalidOperationException or TaskCanceledException)
        {
            // Persistence is best effort; a blocked storage must never break sign in or sign out.
        }
    }
}
