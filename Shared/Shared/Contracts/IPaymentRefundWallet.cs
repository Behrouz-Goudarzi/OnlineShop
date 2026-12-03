namespace OnlineShop.Shared.Contracts;

/// <summary>
/// Loyalty's private cross-module boundary for Payments refund credits. Unlike a generic wallet
/// credit, this operation binds the ledger movement to one immutable Payments refund ID.
/// </summary>
public interface IPaymentRefundCreditEvidenceReader
{
    Task<PaymentRefundCreditEvidence?> FindAsync(Guid paymentRefundId,
        CancellationToken cancellationToken = default);
}

public interface IPaymentRefundWallet : IPaymentRefundCreditEvidenceReader
{
    Task<WalletMovement> CreditAsync(Guid paymentRefundId, Guid userId, decimal refundAmount,
        string refundCurrency, string reason, string reference, string idempotencyKey,
        CancellationToken cancellationToken = default);

}

/// <summary>Persisted evidence of both the source refund and the amount actually credited by Loyalty.</summary>
public sealed record PaymentRefundCreditEvidence(Guid PaymentRefundId, Guid WalletTransactionId, Guid UserId,
    decimal Amount, string? Currency, decimal? SourceRefundAmount, string? SourceRefundCurrency,
    bool IsRefundCredit);
