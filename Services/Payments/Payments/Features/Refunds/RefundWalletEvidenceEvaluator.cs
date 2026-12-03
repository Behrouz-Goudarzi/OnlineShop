using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Payments.Domain.Refunds;
using OnlineShop.Services.Payments.Domain.Refunds.Enumerations;
using OnlineShop.Services.Payments.Domain.Refunds.StronglyTypeds;
using OnlineShop.Services.Payments.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Payments.Features.Refunds;

internal enum RefundWalletEvidenceStatus
{
    MatchingEvidence,
    EvidenceNotFound,
    ConflictingEvidence,
    OutOfScopeWallet
}

internal sealed record RefundWalletEvidenceEvaluation(RefundWalletEvidenceStatus Status,
    Guid? RefundId, Guid? WalletTransactionId, Guid? RefundBeneficiaryId, Guid? EvidenceBeneficiaryId,
    decimal? RefundAmount, string? RefundCurrency, decimal? EvidenceSourceRefundAmount,
    string? EvidenceSourceRefundCurrency, decimal? CreditedAmount, string? CreditedCurrency);

/// <summary>
/// Reads persisted refund terms and Loyalty's immutable ledger evidence. This class has no wallet
/// write capability and its result never changes a refund or initiates a financial action.
/// </summary>
internal sealed class RefundWalletEvidenceEvaluator(PaymentsDbContext db,
    IPaymentRefundCreditEvidenceReader walletEvidence)
{
    internal async Task<RefundWalletEvidenceEvaluation> EvaluateAsync(Guid refundId,
        CancellationToken cancellationToken = default)
    {
        var refund = await db.Set<Refund>().AsNoTracking()
            .SingleOrDefaultAsync(row => row.Id == RefundId.From(refundId), cancellationToken);
        if (refund is null)
            throw new KeyNotFoundException("The persisted refund was not found.");

        if (refund.Destination != RefundDestination.Wallet)
            return new(RefundWalletEvidenceStatus.OutOfScopeWallet, refund.Id.Value, null,
                refund.RecipientId, null, refund.Amount, refund.Currency, null, null, null, null);

        // Deliberately do not catch read failures: an unavailable Loyalty ledger is not missing evidence.
        var movement = await walletEvidence.FindAsync(refund.Id.Value, cancellationToken);
        if (movement is null)
            return new(RefundWalletEvidenceStatus.EvidenceNotFound, refund.Id.Value, null,
                refund.RecipientId, null, refund.Amount, refund.Currency, null, null, null, null);

        return Compare(refund, movement);
    }

    internal static RefundWalletEvidenceEvaluation Compare(Refund refund,
        PaymentRefundCreditEvidence movement)
    {
        var matches = movement.PaymentRefundId == refund.Id.Value
            && movement.IsRefundCredit
            && refund.Destination == RefundDestination.Wallet
            && refund.RecipientId is { } recipientId && movement.UserId == recipientId
            && movement.SourceRefundAmount == refund.Amount
            && CurrencyMatches(movement.SourceRefundCurrency, refund.Currency);

        return new(matches ? RefundWalletEvidenceStatus.MatchingEvidence : RefundWalletEvidenceStatus.ConflictingEvidence,
            refund.Id.Value, movement.WalletTransactionId, refund.RecipientId, movement.UserId,
            refund.Amount, refund.Currency, movement.SourceRefundAmount, movement.SourceRefundCurrency,
            movement.Amount, movement.Currency);
    }

    private static bool CurrencyMatches(string? left, string right) =>
        !string.IsNullOrWhiteSpace(left)
        && string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);
}
