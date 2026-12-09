using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OnlineShop.Services.Payments.Domain.Refunds;
using OnlineShop.Services.Payments.Domain.Refunds.Enumerations;
using OnlineShop.Services.Payments.Domain.Transactions;
using OnlineShop.Services.Payments.Domain.Transactions.Enumerations;
using OnlineShop.Services.Payments.Domain.Transactions.StronglyTypeds;
using OnlineShop.Services.Payments.Infrastructure;
using OnlineShop.Services.Payments.Persistence;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Payments.Features.Refunds;

internal sealed record RefundOutcome(bool Succeeded, string? ErrorCode, string? Message, Refund? Refund);

/// <summary>A newly registered intent carries a one-use capability that is never created by replay.</summary>
internal sealed class RefundRegistration(RefundOutcome outcome, Guid? recipientId, bool isNew)
{
    private int _executionClaimConsumed;

    internal RefundOutcome Outcome { get; } = outcome;
    internal Guid? RecipientId { get; } = recipientId;
    internal bool IsNew { get; } = isNew;
    internal bool TryConsumeExecutionClaim() => IsNew && Interlocked.Exchange(ref _executionClaimConsumed, 1) == 0;
}

/// <summary>
/// Registers a durable refund obligation before executing its one initial financial action. Replays are read-only;
/// only the registration result for a newly committed row carries authority to start that action.
/// </summary>
internal sealed class RefundService(PaymentsDbContext db, IPaymentGateway gateway, IOrderPaymentReader orders,
    RefundCompletionService completion, IRefundResultWriter resultWriter,
    RefundWalletEvidenceEvaluator walletEvidenceEvaluator, ILogger<RefundService> logger)
{
    internal const string AlreadyRefunded = "payment.already_refunded";
    internal const string ActiveRefundInProgress = "payment.refund_in_progress";
    internal const string NotPaid = "payment.not_paid";
    internal const string AmountInvalid = "payment.refund_amount_invalid";
    internal const string CurrencyUnverifiable = "payment.refund_currency_unverifiable";
    internal const string CurrencyRequired = "payment.refund_currency_required";
    internal const string CurrencyMismatch = "payment.refund_currency_mismatch";
    internal const string ReconciliationRequired = "payment.refund_reconciliation_required";
    internal const string IdempotencyKeyReused = ErrorCodes.IdempotencyKeyReused;

    /// <summary>Direct entry point. It owns the intent transaction and executes only after that commit succeeds.</summary>
    public async Task<RefundOutcome> RefundAsync(Guid orderId, decimal amount, RefundDestination destination,
        string reason, string? requestedCurrency, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetAsync(orderId, null, cancellationToken);
        var registration = await RegisterAsync(orderId, amount, destination, requestedCurrency, reason, idempotencyKey,
            order?.CustomerId, null, cancellationToken);
        if (!registration.IsNew) return registration.Outcome;
        if (db.Database.CurrentTransaction is not null)
            return registration.Outcome;
        return await ExecuteInitialAfterCommitAsync(registration, cancellationToken);
    }

    /// <summary>
    /// Persists the obligation in the caller's transaction when one exists. It never commits a caller-owned
    /// transaction and never calls the gateway or wallet.
    /// </summary>
    internal async Task<RefundRegistration> RegisterAsync(Guid orderId, decimal amount,
        RefundDestination requestedDestination, string? requestedCurrency, string reason, string idempotencyKey, Guid? recipientId,
        Guid? sourcePaymentTransactionId, CancellationToken cancellationToken, Guid? returnRequestId = null)
    {
        var key = idempotencyKey.Trim();
        var existing = await db.Set<Refund>().FirstOrDefaultAsync(refund => refund.IdempotencyKey == key,
            cancellationToken);
        var replay = ReplayExisting(existing, orderId, amount, requestedDestination, requestedCurrency, recipientId,
            sourcePaymentTransactionId, returnRequestId);
        if (replay is not null)
            return await CreateReplayRegistrationAsync(existing, replay, cancellationToken);
        if (returnRequestId is { } initialReturnId)
        {
            var linked = await db.Set<Refund>().FirstOrDefaultAsync(refund => refund.ReturnRequestId == initialReturnId,
                cancellationToken);
            var linkedReplay = ReplayLinkedReturn(linked, orderId, amount, requestedDestination, requestedCurrency,
                recipientId);
            if (linkedReplay is not null)
                return await CreateReplayRegistrationAsync(linked, linkedReplay, cancellationToken);
        }

        if (amount <= 0)
            return Invalid(AmountInvalid, "مبلغ بازگشت باید بزرگ‌تر از صفر باشد.");

        // The direct endpoint owns this transaction. ConfirmPaymentEndpoint supplies its settlement transaction;
        // this service deliberately leaves that transaction and both locks to the caller.
        var ownsTransaction = db.Database.CurrentTransaction is null;
        await using var transaction = ownsTransaction
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;

        await AcquireOrderLockAsync(orderId, cancellationToken);
        if (returnRequestId is { } lockedReturnId)
            await AcquireReturnRequestLockAsync(lockedReturnId, cancellationToken);
        await AcquireIdempotencyKeyLockAsync(key, cancellationToken);

        existing = await db.Set<Refund>().FirstOrDefaultAsync(refund => refund.IdempotencyKey == key,
            cancellationToken);
        replay = ReplayExisting(existing, orderId, amount, requestedDestination, requestedCurrency, recipientId,
            sourcePaymentTransactionId, returnRequestId);
        if (replay is not null) return new RefundRegistration(replay, existing?.RecipientId, false);
        if (returnRequestId is { } returnId)
        {
            var linked = await db.Set<Refund>().FirstOrDefaultAsync(refund => refund.ReturnRequestId == returnId,
                cancellationToken);
            var linkedReplay = ReplayLinkedReturn(linked, orderId, amount, requestedDestination, requestedCurrency,
                recipientId);
            if (linkedReplay is not null) return new RefundRegistration(linkedReplay, linked?.RecipientId, false);
        }

        // A callback/verification transaction can commit a successful second payment together with this exact
        // token-linked rejection marker. Treat every such marker as unresolved: this repository has no durable
        // resolution record. The shared settlement lock makes this check and the cap query serialize with both
        // callback and worker commits, so they cannot observe opposite sides of that commit.
        var unresolvedRejectedRegistration = await db.Set<PaymentTransaction>()
            .Where(payment => payment.OrderId == orderId && payment.Status == PaymentTransactionStatus.Succeeded)
            .Join(db.Set<GatewayCallback>().Where(callback =>
                    callback.Outcome == "overpaid:refund-not-registered"
                    || callback.Outcome == "verified:overpaid:refund-not-registered"),
                payment => payment.Token,
                callback => callback.Token,
                (payment, callback) => payment.Id)
            .AnyAsync(cancellationToken);
        if (unresolvedRejectedRegistration)
            return Invalid(ReconciliationRequired,
                "برای این سفارش یک ثبت بازپرداخت رد شده و نیازمند تطبیق است؛ تا تعیین تکلیف درخواست تازه پذیرفته نمی‌شود.");

        var paidTransactions = await db.Set<PaymentTransaction>()
            .Where(payment => payment.OrderId == orderId && payment.Status == PaymentTransactionStatus.Succeeded)
            .OrderByDescending(payment => payment.SettledAt)
            .ToListAsync(cancellationToken);
        if (paidTransactions.Count == 0)
            return Invalid(NotPaid, "برای این سفارش پرداخت موفقی ثبت نشده است.");

        // The cap is meaningful only when every persisted amount uses one known unit. Do not mix
        // TOM and IRR, or silently drop a historical row whose unit cannot be established.
        var paymentCurrency = NormalizeSupportedCurrency(paidTransactions[0].Currency);
        if (paymentCurrency is null || paidTransactions.Any(payment =>
                NormalizeSupportedCurrency(payment.Currency) != paymentCurrency))
            return Invalid(CurrencyUnverifiable,
                "واحد پرداخت‌های موفق سفارش یکسان یا قابل‌تأیید نیست؛ بازپرداخت تا زمان تطبیق متوقف شد.");

        var effectiveRefunds = await db.Set<Refund>()
            // Requested refunds reserve their liability until the outcome is resolved.
            .Where(refund => refund.OrderId == orderId && refund.Status != RefundStatus.Failed)
            .ToListAsync(cancellationToken);
        if (effectiveRefunds.Any(refund => NormalizeSupportedCurrency(refund.Currency) != paymentCurrency))
            return Invalid(CurrencyUnverifiable,
                "واحد یک بازپرداخت قبلی با پرداخت‌های سفارش سازگار نیست؛ بازپرداخت تا زمان تطبیق متوقف شد.");

        var paid = paidTransactions.Sum(payment => payment.Amount);
        var alreadyRefunded = effectiveRefunds.Sum(refund => refund.Amount);
        if (paid <= 0)
            return Invalid(NotPaid, "برای این سفارش پرداخت موفقی ثبت نشده است.");

        var sourcePayment = sourcePaymentTransactionId is { } explicitId
            ? paidTransactions.FirstOrDefault(payment => payment.Id == PaymentTransactionId.From(explicitId))
            : paidTransactions.FirstOrDefault();
        if (sourcePayment is null)
            return Invalid(NotPaid, "پرداخت مبنای بازگشت برای این سفارش در دسترس نیست.");
        if (string.IsNullOrWhiteSpace(requestedCurrency))
            return Invalid(CurrencyRequired, "واحد مبلغ بازگشت را مشخص کنید.");
        if (NormalizeSupportedCurrency(requestedCurrency) != paymentCurrency)
            return Invalid(CurrencyMismatch, "واحد انتخاب‌شده با واحد پرداخت مبنا سازگار نیست.");

        var refund = Refund.Request(orderId, sourcePayment.Id.Value, amount, sourcePayment.Currency,
            requestedDestination, reason, key, DateTimeOffset.UtcNow, recipientId, requestedDestination, returnRequestId);
        try
        {
            refund.EnsureWithinPaid(paid, alreadyRefunded);
        }
        catch (InvalidOperationException failure)
        {
            return Invalid(AlreadyRefunded, failure.Message);
        }

        var paymentRefundInProgress = await db.Set<Refund>().AnyAsync(existingRefund =>
            existingRefund.PaymentTransactionId == sourcePayment.Id.Value
            && existingRefund.Status == RefundStatus.Requested, cancellationToken);
        if (paymentRefundInProgress)
            return Invalid(ActiveRefundInProgress, "An active refund is already registered for this payment.");

        db.Set<Refund>().Add(refund);
        // This writes within the active transaction. It is a commit only for a direct request that this service owns.
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
            await transaction.CommitAsync(cancellationToken);

        return new RefundRegistration(new RefundOutcome(false, RefundCompletionService.Pending,
            "درخواست بازپرداخت ثبت شد و در انتظار تعیین نتیجه است.", refund), recipientId, true);
    }

    /// <summary>
    /// May be called only with the one-use result of a new registration and after the caller's commit succeeded.
    /// An existing Requested row, including a replay, can never reconstruct this execution claim.
    /// </summary>
    internal async Task<RefundOutcome> ExecuteInitialAfterCommitAsync(RefundRegistration registration,
        CancellationToken cancellationToken)
    {
        if (db.Database.CurrentTransaction is not null)
            return registration.Outcome;

        if (!registration.IsNew || !registration.TryConsumeExecutionClaim())
            return registration.Outcome;

        var registered = registration.Outcome.Refund;
        if (registered is null) return registration.Outcome;

        // No-tracking SQL read confirms that the intent became visible after commit before any financial call.
        var committed = await db.Set<Refund>().AsNoTracking()
            .FirstOrDefaultAsync(refund => refund.Id == registered.Id, cancellationToken);
        if (committed is null || committed.Status != RefundStatus.Requested
            || committed.OrderId != registered.OrderId || committed.IdempotencyKey != registered.IdempotencyKey
            || committed.Amount != registered.Amount || committed.Currency != registered.Currency
            || committed.PaymentTransactionId != registered.PaymentTransactionId
            || committed.RecipientId != registration.RecipientId
            || committed.RequestedDestination != registered.RequestedDestination
            || committed.ReturnRequestId != registered.ReturnRequestId)
            return registration.Outcome;

        var expectedPersistedDestination = committed.Destination;
        var refund = await db.Set<Refund>().FirstAsync(item => item.Id == registered.Id, cancellationToken);
        var effectToken = cancellationToken.IsCancellationRequested ? CancellationToken.None : cancellationToken;
        GatewayRefund? gatewayResult = null;
        if (refund.Destination == RefundDestination.Gateway)
        {
            PaymentTransaction? source = null;
            if (refund.PaymentTransactionId is { } sourceId)
            {
                var sourcePaymentId = PaymentTransactionId.From(sourceId);
                source = await db.Set<PaymentTransaction>().AsNoTracking()
                    .FirstOrDefaultAsync(payment => payment.Id == sourcePaymentId, effectToken);
            }
            if (source is null)
            {
                refund.MarkPending("پرداخت مبنای بازپرداخت در دسترس نیست؛ نیاز به تطبیق دارد.");
            }
            else
            {
                try
                {
                    gatewayResult = await gateway.RefundAsync(source.Token, refund.Amount, effectToken);
                }
                catch (OperationCanceledException)
                {
                    gatewayResult = GatewayRefund.Unknown("Gateway refund outcome is unknown.");
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "Gateway refund outcome is unknown; refund remains pending.");
                    gatewayResult = GatewayRefund.Unknown("Gateway refund outcome is unknown.");
                }
            }
        }

        if (refund.Destination == RefundDestination.Gateway && gatewayResult is null)
        {
            // Resolve the persisted row only after acquiring its short result-write lock.
            return await CompleteGatewayResultAsync(committed, refund, registration.RecipientId, null);
        }

        if (refund.Destination == RefundDestination.Gateway
            && (gatewayResult!.Status != GatewayRefundStatus.Declined || refund.ReturnRequestId is not null))
            return await CompleteGatewayResultAsync(committed, refund, registration.RecipientId, gatewayResult);

        if (refund.Destination == RefundDestination.Wallet
            || gatewayResult!.Status == GatewayRefundStatus.Declined)
        {
            await completion.CompleteAsync(refund, registration.RecipientId, gatewayResult, DateTimeOffset.UtcNow,
                effectToken);
        }

        if (refund.Destination == RefundDestination.Wallet)
        {
            var write = await resultWriter.RecordInitialWalletResultAsync(committed, refund, expectedPersistedDestination,
                cancellationToken.IsCancellationRequested ? CancellationToken.None : cancellationToken);
            if ((write.Status is RefundResultWriteStatus.Recorded or RefundResultWriteStatus.AlreadyRecorded)
                && write.PersistedRefund is { } persistedRefund)
                return persistedRefund.IsSucceeded
                    ? new RefundOutcome(true, null, null, persistedRefund)
                    : new RefundOutcome(false, RefundCompletionService.Pending,
                        "بازپرداخت در وضعیت معلق است و نیاز به پیگیری دارد.", persistedRefund);

            return new RefundOutcome(false, RefundCompletionService.Pending,
                "نتیجهٔ بازپرداخت با وضعیت ثبت‌شده تطبیق ندارد و نیازمند پیگیری است.", null);
        }

        // Persist the result in a separate Payments transaction, after the wallet/gateway has returned.
        // If this commit is uncertain the API does not report success; the durable Requested row reserves the cap.
        var persistenceToken = cancellationToken.IsCancellationRequested ? CancellationToken.None : cancellationToken;
        await using var resultTransaction = await db.Database.BeginTransactionAsync(persistenceToken);
        await db.SaveChangesAsync(persistenceToken);
        await resultTransaction.CommitAsync(persistenceToken);

        return refund.IsSucceeded
            ? new RefundOutcome(true, null, null, refund)
            : new RefundOutcome(false, RefundCompletionService.Pending,
                "بازپرداخت در وضعیت معلق است و نیاز به پیگیری دارد.", refund);
    }

    private async Task<RefundOutcome> CompleteGatewayResultAsync(Refund committedIntent, Refund staleRefund,
        Guid? recipientId, GatewayRefund? gatewayResult)
    {
        var unresolvedReason = staleRefund.FailureReason;
        db.Entry(staleRefund).State = EntityState.Detached;

        // Once the external gateway has returned, cancellation must not prevent recording its known result.
        await using var resultTransaction = await db.Database.BeginTransactionAsync(CancellationToken.None);
        var current = await db.Set<Refund>()
            .FromSqlInterpolated($"""
                SELECT * FROM [Payments].[Refunds] WITH (UPDLOCK, HOLDLOCK)
                WHERE [Id] = {committedIntent.Id.Value}
                """)
            .SingleOrDefaultAsync(CancellationToken.None);

        if (current is null || !MatchesRefundIdentity(current, committedIntent))
        {
            await resultTransaction.RollbackAsync(CancellationToken.None);
            return GatewayResultNoLongerMatches();
        }

        if (current.Status == RefundStatus.Succeeded)
        {
            await resultTransaction.RollbackAsync(CancellationToken.None);
            var normalizedGatewayReference = string.IsNullOrWhiteSpace(gatewayResult?.Reference)
                ? null
                : gatewayResult.Reference.Trim();
            return gatewayResult?.Status == GatewayRefundStatus.Succeeded
                && current.Destination == RefundDestination.Gateway
                && current.Reference == normalizedGatewayReference
                    ? new RefundOutcome(true, null, null, current)
                    : GatewayResultNoLongerMatches();
        }

        if (current.Status != RefundStatus.Requested || current.Destination != RefundDestination.Gateway
            || !MatchesCommittedState(current, committedIntent))
        {
            await resultTransaction.RollbackAsync(CancellationToken.None);
            return GatewayResultNoLongerMatches();
        }

        if (gatewayResult is null)
            current.MarkPending(unresolvedReason ?? "Gateway refund could not be resolved.");
        else
            await completion.CompleteAsync(current, recipientId, gatewayResult, DateTimeOffset.UtcNow,
                CancellationToken.None);

        await db.SaveChangesAsync(CancellationToken.None);
        await resultTransaction.CommitAsync(CancellationToken.None);

        return current.IsSucceeded
            ? new RefundOutcome(true, null, null, current)
            : new RefundOutcome(false, RefundCompletionService.Pending,
                "Gateway refund remains unresolved and requires follow-up.", current);
    }

    private static bool MatchesRefundIdentity(Refund current, Refund committed) =>
        current.Id == committed.Id
        && current.OrderId == committed.OrderId
        && current.PaymentTransactionId == committed.PaymentTransactionId
        && current.ReturnRequestId == committed.ReturnRequestId
        && current.Amount == committed.Amount
        && current.Currency == committed.Currency
        && current.RequestedDestination == committed.RequestedDestination
        && current.Reason == committed.Reason
        && current.IdempotencyKey == committed.IdempotencyKey
        && current.RecipientId == committed.RecipientId;

    private static bool MatchesCommittedState(Refund current, Refund committed) =>
        current.Destination == committed.Destination
        && current.Reference == committed.Reference
        && current.FailureReason == committed.FailureReason
        && current.CompletedAt == committed.CompletedAt;

    private static RefundOutcome GatewayResultNoLongerMatches() =>
        new(false, RefundCompletionService.Pending,
            "The refund changed while the gateway request was in progress; reconciliation is required.", null);

    private static RefundRegistration Invalid(string code, string message) =>
        new(new RefundOutcome(false, code, message, null), null, false);

    private async Task<RefundRegistration> CreateReplayRegistrationAsync(Refund? existing, RefundOutcome replay,
        CancellationToken cancellationToken)
    {
        if (existing is not null && replay.ErrorCode is null)
            replay = await RecoverWalletEvidenceAsync(existing, replay, cancellationToken);
        return new RefundRegistration(replay, existing?.RecipientId, false);
    }

    private async Task<RefundOutcome> RecoverWalletEvidenceAsync(Refund refund, RefundOutcome replay,
        CancellationToken cancellationToken)
    {
        if (refund.Status != RefundStatus.Requested || refund.Destination != RefundDestination.Wallet
            || db.Database.CurrentTransaction is not null)
            return replay;

        var evaluation = await walletEvidenceEvaluator.EvaluateAsync(refund.Id.Value, cancellationToken);
        if (evaluation.Status == RefundWalletEvidenceStatus.ConflictingEvidence)
        {
            LogConflictingWalletEvidence(evaluation, refund);
            return replay;
        }
        if (evaluation.Status != RefundWalletEvidenceStatus.MatchingEvidence)
            return replay;

        var write = await resultWriter.RecordWalletEvidenceAsync(refund.Id.Value, DateTimeOffset.UtcNow,
            cancellationToken);
        if (write.PersistedRefund is { IsSucceeded: true } completed)
            return new RefundOutcome(true, null, null, completed);

        if (write.Status == RefundResultWriteStatus.EvidenceRejected
            && write.PersistedRefund is { Status: RefundStatus.Requested, Destination: RefundDestination.Wallet } current)
        {
            var currentEvaluation = await walletEvidenceEvaluator.EvaluateAsync(current.Id.Value, cancellationToken);
            if (currentEvaluation.Status == RefundWalletEvidenceStatus.ConflictingEvidence)
                LogConflictingWalletEvidence(currentEvaluation, current);
        }

        if (write.PersistedRefund is not { } persisted)
            return replay;
        return new RefundOutcome(false, RefundCompletionService.Pending,
            "Wallet credit evidence was not recorded; refund remains pending reconciliation.", persisted);
    }

    private void LogConflictingWalletEvidence(RefundWalletEvidenceEvaluation evaluation, Refund refund) =>
        logger.LogWarning(
            "Wallet refund evidence conflicts with the pending Payments result. {SettlementGap} {PaymentRefundId} {OrderId} {PaymentTransactionId} {ExpectedOwnerId} {EvidenceOwnerId} {ExpectedAmount} {EvidenceSourceAmount}",
            "RefundWalletEvidenceConflict", refund.Id.Value, refund.OrderId, refund.PaymentTransactionId,
            evaluation.RefundBeneficiaryId, evaluation.EvidenceBeneficiaryId, evaluation.RefundAmount,
            evaluation.EvidenceSourceRefundAmount);

    private static RefundOutcome? ReplayExisting(Refund? existing, Guid requestedOrderId, decimal requestedAmount,
        RefundDestination requestedDestination, string? requestedCurrency, Guid? requestedRecipientId,
        Guid? sourcePaymentTransactionId, Guid? returnRequestId)
    {
        if (existing is null) return null;
        var normalizedAmount = decimal.Round(requestedAmount, 2, MidpointRounding.AwayFromZero);
        if (existing.OrderId != requestedOrderId || existing.Amount != normalizedAmount
            || (existing.RequestedDestination is { } original && original != requestedDestination)
            || (!string.IsNullOrWhiteSpace(requestedCurrency)
                && !string.Equals(existing.Currency.Trim(), requestedCurrency.Trim(), StringComparison.OrdinalIgnoreCase))
            || (existing.RecipientId is { } recipient && recipient != requestedRecipientId)
            || (sourcePaymentTransactionId is { } sourceId && existing.PaymentTransactionId is { } existingSourceId
                && sourceId != existingSourceId)
            || existing.ReturnRequestId != returnRequestId)
            return new RefundOutcome(false, IdempotencyKeyReused,
                "این کلید قبلاً برای درخواست بازپرداخت دیگری استفاده شده است.", null);

        return new RefundOutcome(existing.IsSucceeded, null, null, existing);
    }

    private static RefundOutcome? ReplayLinkedReturn(Refund? existing, Guid requestedOrderId, decimal requestedAmount,
        RefundDestination requestedDestination, string? requestedCurrency, Guid? requestedRecipientId)
    {
        if (existing is null) return null;
        var normalizedAmount = decimal.Round(requestedAmount, 2, MidpointRounding.AwayFromZero);
        if (existing.OrderId != requestedOrderId || existing.Amount != normalizedAmount
            || existing.RequestedDestination != requestedDestination
            || string.IsNullOrWhiteSpace(requestedCurrency)
            || !string.Equals(existing.Currency.Trim(), requestedCurrency.Trim(), StringComparison.OrdinalIgnoreCase)
            || existing.RecipientId != requestedRecipientId)
            return Invalid(IdempotencyKeyReused,
                "این مرجوعی پیش‌تر با مشخصات مالی دیگری ثبت شده است.").Outcome;

        return new RefundOutcome(existing.IsSucceeded, null, null, existing);
    }

    private static string? NormalizeSupportedCurrency(string? currency) => currency?.Trim().ToUpperInvariant() switch
    {
        "IRR" => "IRR",
        "TOM" => "TOM",
        _ => null
    };

    private async Task AcquireOrderLockAsync(Guid orderId, CancellationToken cancellationToken)
    {
        // This is the same transaction-owned lock used by callback and verification settlement. Reacquiring
        // it from RegisterAsync is safe when those callers already own it and preserves one order-wide sequence.
        var resource = $"payments.settle.{orderId:N}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @result < 0
            BEGIN
                DECLARE @message nvarchar(400) = CONCAT(N'Could not take the refund lock (code ', @result, N').');
                THROW 51000, @message, 1;
            END
            """, cancellationToken);
    }

    private async Task AcquireIdempotencyKeyLockAsync(string key, CancellationToken cancellationToken)
    {
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            SELECT [Id]
            FROM [Payments].[Refunds] WITH (UPDLOCK, HOLDLOCK, INDEX([IX_Refunds_IdempotencyKey]))
            WHERE [IdempotencyKey] = {key};
            """, cancellationToken);
    }

    private async Task AcquireReturnRequestLockAsync(Guid returnRequestId, CancellationToken cancellationToken)
    {
        var resource = $"payments.refund.return.{returnRequestId:N}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @result < 0
            BEGIN
                DECLARE @message nvarchar(400) = CONCAT(N'Could not take the return-refund lock (code ', @result, N').');
                THROW 51000, @message, 1;
            END
            """, cancellationToken);
    }
}
