namespace OnlineShop.Shared.Contracts;

/// <summary>What a wallet movement did, and the balance the customer now has.</summary>
public sealed record WalletMovement(bool Succeeded, decimal Balance, string? ErrorCode, string? Message)
{
    public static WalletMovement Ok(decimal balance) => new(true, balance, null, null);
    public static WalletMovement Failed(string code, string message, decimal balance) =>
        new(false, balance, code, message);
}

/// <summary>
/// Generic wallet operations as other modules see them. Payments refund credits use the dedicated
/// <see cref="IPaymentRefundWallet"/> contract so their ledger rows carry the immutable refund ID.
/// Operations are idempotent by key (D-15) and debits refuse to move the balance below zero (D-31b).
/// </summary>
public interface IWalletService
{
    Task<WalletMovement> CreditAsync(Guid userId, decimal amount, string reason, string reference,
        string idempotencyKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a refund credit only when no prior movement has the refund key. An existing movement
    /// cannot prove this refund obligation until Loyalty stores a durable Payments obligation identity.
    /// </summary>
    Task<WalletMovement> CreditRefundAsync(Guid userId, decimal amount, string currency, string reason, string reference,
        string idempotencyKey, CancellationToken cancellationToken = default);

    Task<WalletMovement> DebitAsync(Guid userId, decimal amount, string reason, string reference,
        string idempotencyKey, CancellationToken cancellationToken = default);

    Task<decimal> GetBalanceAsync(Guid userId, CancellationToken cancellationToken = default);
}
