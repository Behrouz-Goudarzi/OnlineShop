using OnlineShop.Services.Loyalty.Domain.Wallets.Enumerations;
using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Loyalty.Domain.Wallets;

/// <summary>
/// One append-only line of a wallet. <see cref="Amount"/> is signed: a credit is positive and a
/// debit is negative, so the balance is the plain sum and a reader never has to know the enum.
/// </summary>
public sealed class WalletTransaction : Entity<Guid>
{
    private WalletTransaction() : base(default) { Reason = string.Empty; Reference = string.Empty; IdempotencyKey = string.Empty; }

    private WalletTransaction(Guid id, Guid walletId, Guid userId, decimal amount, WalletTransactionKind kind,
        string reason, string reference, string idempotencyKey, DateTimeOffset now) : base(id)
    {
        WalletId = walletId;
        UserId = userId;
        Amount = amount;
        Kind = kind;
        Reason = reason;
        Reference = reference;
        IdempotencyKey = idempotencyKey;
        CreatedAt = now;
    }

    public Guid WalletId { get; private set; }
    public Guid UserId { get; private set; }
    public decimal Amount { get; private set; }
    public WalletTransactionKind Kind { get; private set; }
    public string Reason { get; private set; }
    public string Reference { get; private set; }
    /// <summary>Unique per wallet: a retried refund or credit writes one row, not two (D-15).</summary>
    public string IdempotencyKey { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static WalletTransaction Create(Guid walletId, Guid userId, decimal amount, WalletTransactionKind kind,
        string reason, string reference, string idempotencyKey, DateTimeOffset now) =>
        new(Guid.NewGuid(), walletId, userId, amount, kind, reason, reference, idempotencyKey, now);
}
