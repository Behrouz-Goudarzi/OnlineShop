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
        string reason, string reference, string idempotencyKey, DateTimeOffset now, string? currency,
        Guid? paymentRefundId, decimal? paymentRefundAmount, string? paymentRefundCurrency) : base(id)
    {
        WalletId = walletId;
        UserId = userId;
        Amount = amount;
        Kind = kind;
        Reason = reason;
        Reference = reference;
        IdempotencyKey = idempotencyKey;
        CreatedAt = now;
        Currency = currency;
        PaymentRefundId = paymentRefundId;
        PaymentRefundAmount = paymentRefundAmount;
        PaymentRefundCurrency = paymentRefundCurrency;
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
    /// <summary>Currency of the signed amount as recorded at movement time; null only for legacy rows.</summary>
    public string? Currency { get; private set; }
    /// <summary>Immutable Payments obligation identity; null for legacy and non-Payments movements.</summary>
    public Guid? PaymentRefundId { get; private set; }
    /// <summary>The source refund amount/currency, retained to reject reuse of an ID for a different obligation.</summary>
    public decimal? PaymentRefundAmount { get; private set; }
    public string? PaymentRefundCurrency { get; private set; }

    public static WalletTransaction Create(Guid walletId, Guid userId, decimal amount, WalletTransactionKind kind,
        string reason, string reference, string idempotencyKey, DateTimeOffset now, string? currency,
        Guid? paymentRefundId = null, decimal? paymentRefundAmount = null, string? paymentRefundCurrency = null) =>
        new(Guid.NewGuid(), walletId, userId, amount, kind, reason, reference, idempotencyKey, now, currency,
            paymentRefundId, paymentRefundAmount, paymentRefundCurrency);
}
