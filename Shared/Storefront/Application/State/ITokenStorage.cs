namespace OnlineShop.Storefront.Application.State;

/// <summary>
/// Keeps the long-lived refresh token across browser reloads. Only the refresh token is stored;
/// the short-lived access token stays in memory so a stolen storage snapshot cannot be replayed
/// against the API for long.
/// </summary>
public interface ITokenStorage
{
    ValueTask<PersistedSession?> ReadAsync(CancellationToken cancellationToken = default);
    ValueTask WriteAsync(PersistedSession session, CancellationToken cancellationToken = default);
    ValueTask ClearAsync(CancellationToken cancellationToken = default);
}

/// <summary>The part of the session that survives a page reload.</summary>
public sealed record PersistedSession(string RefreshToken, DateTimeOffset? ExpiresAt);
