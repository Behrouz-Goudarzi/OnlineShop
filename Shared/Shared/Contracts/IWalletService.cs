namespace OnlineShop.Shared.Contracts;

/// <summary>What a wallet movement did, and the balance the customer now has.</summary>
public sealed record WalletMovement(bool Succeeded, decimal Balance, string? ErrorCode, string? Message)
{
    public static WalletMovement Ok(decimal balance) => new(true, balance, null, null);
    public static WalletMovement Failed(string code, string message, decimal balance) =>
        new(false, balance, code, message);
}

/// <summary>
/// The wallet as other modules see it. Payments hands a refund back through <see cref="CreditAsync"/>,
/// and checkout spends through <see cref="DebitAsync"/>. Both are idempotent by key (D-15) and both
/// refuse to move the balance below zero (D-31b).
/// </summary>
public interface IWalletService
{
    Task<WalletMovement> CreditAsync(Guid userId, decimal amount, string reason, string reference,
        string idempotencyKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Credits a refund or confirms an existing movement only when its owner, amount, kind,
    /// reference and idempotency key exactly match this refund.
    /// </summary>
    Task<WalletMovement> CreditRefundAsync(Guid userId, decimal amount, string reason, string reference,
        string idempotencyKey, CancellationToken cancellationToken = default);

    Task<WalletMovement> DebitAsync(Guid userId, decimal amount, string reason, string reference,
        string idempotencyKey, CancellationToken cancellationToken = default);

    Task<decimal> GetBalanceAsync(Guid userId, CancellationToken cancellationToken = default);
}
