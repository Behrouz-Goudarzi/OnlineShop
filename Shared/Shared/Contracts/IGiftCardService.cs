namespace OnlineShop.Shared.Contracts;

/// <summary>The card a checkout asked about, as the storefront may show it.</summary>
public sealed record GiftCardSnapshot(Guid Id, string Code, decimal Balance, string Currency, bool Spendable,
    string? Status, DateTimeOffset? ExpiresAt);

public interface IGiftCardReader
{
    /// <summary>Returns null when no card carries the code. Never reveals a card to a non-owner path.</summary>
    Task<GiftCardSnapshot?> FindAsync(string code, CancellationToken cancellationToken = default);
}
