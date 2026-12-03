using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Payments.Domain.Refunds;
using OnlineShop.Services.Payments.Domain.Refunds.Enumerations;
using OnlineShop.Services.Payments.Domain.Refunds.StronglyTypeds;
using OnlineShop.Services.Payments.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Payments.Features.Refunds;

internal enum RefundResultWriteStatus
{
    Recorded,
    AlreadyRecorded,
    Conflict,
    EvidenceRejected
}

internal sealed record RefundResultWriteOutcome(RefundResultWriteStatus Status, Refund? PersistedRefund);

internal interface IRefundResultWriter
{
    Task<RefundResultWriteOutcome> RecordInitialWalletResultAsync(Refund committedIntent, Refund result,
        RefundDestination expectedPersistedDestination, CancellationToken cancellationToken = default);

    Task<RefundResultWriteOutcome> RecordWalletEvidenceAsync(Guid refundId, DateTimeOffset detectedAt,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// The single Payments write boundary for wallet-refund results. It cannot move money or invoke
/// another module; its conditional SQL update arbitrates the initial writer and evidence-based writer.
/// </summary>
internal sealed class RefundResultWriter(PaymentsDbContext db,
    IPaymentRefundCreditEvidenceReader walletEvidence) : IRefundResultWriter
{
    public Task<RefundResultWriteOutcome> RecordInitialWalletResultAsync(Refund committedIntent, Refund result,
        RefundDestination expectedPersistedDestination, CancellationToken cancellationToken = default) =>
        WriteMutationAsync(committedIntent, result, expectedPersistedDestination, cancellationToken);

    public async Task<RefundResultWriteOutcome> RecordWalletEvidenceAsync(Guid refundId, DateTimeOffset detectedAt,
        CancellationToken cancellationToken = default)
    {
        if (db.Database.CurrentTransaction is not null)
            throw new InvalidOperationException("Refund result registration must own its transaction.");

        var refund = await db.Set<Refund>()
            .SingleOrDefaultAsync(item => item.Id == RefundId.From(refundId), cancellationToken);
        if (refund is null)
            return new(RefundResultWriteStatus.Conflict, null);

        var evidence = await walletEvidence.FindAsync(refundId, cancellationToken);
        if (evidence is null || !IsExactCompletionEvidence(refund, evidence))
            return new(RefundResultWriteStatus.EvidenceRejected, refund);

        refund.CompleteWalletCredit(WalletMovementReference(evidence.WalletTransactionId), detectedAt);
        return await WriteMutationAsync(refund, refund, RefundDestination.Wallet, cancellationToken);
    }

    private async Task<RefundResultWriteOutcome> WriteMutationAsync(Refund committedIntent, Refund result,
        RefundDestination expectedPersistedDestination, CancellationToken cancellationToken)
    {
        if (db.Database.CurrentTransaction is not null)
            throw new InvalidOperationException("Refund result registration must own its transaction.");

        // Capture the candidate before detaching it so a later SaveChanges in this scope cannot write
        // this stale aggregate over a concurrent winner.
        var targetStatus = result.Status;
        var targetDestination = result.Destination;
        var targetReference = result.Reference;
        var targetFailureReason = result.FailureReason;
        var targetCompletedAt = result.CompletedAt;
        var expectedId = committedIntent.Id;
        var expectedOrderId = committedIntent.OrderId;
        var expectedPaymentTransactionId = committedIntent.PaymentTransactionId;
        var expectedReturnRequestId = committedIntent.ReturnRequestId;
        var expectedRecipientId = committedIntent.RecipientId;
        var expectedAmount = committedIntent.Amount;
        var expectedCurrency = committedIntent.Currency;
        var expectedRequestedDestination = committedIntent.RequestedDestination;

        db.Entry(result).State = EntityState.Detached;

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var changed = await db.Set<Refund>()
            .Where(item => item.Id == expectedId
                && item.Status == RefundStatus.Requested
                && item.Destination == expectedPersistedDestination
                && item.OrderId == expectedOrderId
                && item.PaymentTransactionId == expectedPaymentTransactionId
                && item.ReturnRequestId == expectedReturnRequestId
                && item.RecipientId == expectedRecipientId
                && item.Amount == expectedAmount
                && item.Currency == expectedCurrency
                && item.RequestedDestination == expectedRequestedDestination)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.Status, targetStatus)
                .SetProperty(item => item.Destination, targetDestination)
                .SetProperty(item => item.Reference, targetReference)
                .SetProperty(item => item.FailureReason, targetFailureReason)
                .SetProperty(item => item.CompletedAt, targetCompletedAt), cancellationToken);

        if (changed == 1)
        {
            await transaction.CommitAsync(cancellationToken);
            var recorded = await ReadCurrentAsync(expectedId, cancellationToken);
            return new(RefundResultWriteStatus.Recorded, recorded);
        }

        await transaction.RollbackAsync(cancellationToken);
        var current = await ReadCurrentAsync(expectedId, cancellationToken);
        return new(IsSameResult(current, committedIntent, targetStatus, targetDestination, targetReference, targetFailureReason,
            targetCompletedAt)
            ? RefundResultWriteStatus.AlreadyRecorded
            : RefundResultWriteStatus.Conflict, current);
    }

    private async Task<Refund?> ReadCurrentAsync(RefundId id, CancellationToken cancellationToken) =>
        await db.Set<Refund>().AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

    private static bool IsSameResult(Refund? current, Refund committedIntent, RefundStatus status,
        RefundDestination destination,
        string? reference, string? failureReason, DateTimeOffset? completedAt) =>
        current is not null && current.Id == committedIntent.Id
        && current.OrderId == committedIntent.OrderId
        && current.PaymentTransactionId == committedIntent.PaymentTransactionId
        && current.ReturnRequestId == committedIntent.ReturnRequestId
        && current.RecipientId == committedIntent.RecipientId
        && current.Amount == committedIntent.Amount
        && current.Currency == committedIntent.Currency
        && current.RequestedDestination == committedIntent.RequestedDestination
        && current.Status == status && current.Destination == destination
        && current.Reference == reference && current.FailureReason == failureReason
        && (completedAt is null ? current.CompletedAt is null : current.CompletedAt is not null);

    internal static string WalletMovementReference(Guid movementId) =>
        $"wallet-movement:{movementId:N}";

    internal static bool IsExactCompletionEvidence(Refund refund, PaymentRefundCreditEvidence? evidence) =>
        evidence is not null
        && refund.Status == RefundStatus.Requested && refund.Destination == RefundDestination.Wallet
        && refund.RecipientId is { } recipientId
        && evidence.PaymentRefundId == refund.Id.Value && evidence.IsRefundCredit
        && evidence.UserId == recipientId
        && evidence.SourceRefundAmount == refund.Amount
        && CurrencyMatches(evidence.SourceRefundCurrency, refund.Currency)
        && evidence.Amount == refund.Amount
        && CurrencyMatches(evidence.Currency, refund.Currency);

    private static bool CurrencyMatches(string? left, string right) =>
        !string.IsNullOrWhiteSpace(left)
        && string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);
}
