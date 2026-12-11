using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Loyalty.Domain.Wallets;
using OnlineShop.Services.Loyalty.Domain.Wallets.Enumerations;
using OnlineShop.Services.Loyalty.Persistence;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Errors;
using OnlineShop.Shared.Seedwork.ValueObjects;

namespace OnlineShop.Services.Loyalty.Features.Wallets;

/// <summary>
/// The only place a wallet balance moves. Every movement is a balance update plus an append-only row
/// inside one database transaction, and a debit can never take the balance below zero (D-36).
/// </summary>
internal sealed class WalletService(LoyaltyDbContext db, Currency currency) : IWalletService, IPaymentRefundWallet
{
    public async Task<WalletMovement> CreditAsync(Guid userId, decimal amount, string reason, string reference,
        string idempotencyKey, CancellationToken cancellationToken = default) =>
        await MoveAsync(userId, amount, WalletTransactionKind.Refund, reason, reference, idempotencyKey, true,
            cancellationToken);

    public async Task<WalletMovement> CreditRefundAsync(Guid userId, decimal amount, string currency, string reason, string reference,
        string idempotencyKey, CancellationToken cancellationToken = default) =>
        await MoveAsync(userId, amount, WalletTransactionKind.Refund, reason, reference, idempotencyKey, true,
            cancellationToken, requireExactReplay: true, refundCurrency: currency);

    public async Task<WalletMovement> CreditAsync(Guid paymentRefundId, Guid userId, decimal refundAmount,
        string refundCurrency, string reason, string reference, string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        if (paymentRefundId == Guid.Empty || userId == Guid.Empty || refundAmount <= 0)
            return WalletMovement.Failed(ErrorCodes.RequestInvalid, "مشخصات اعتبار بازپرداخت معتبر نیست.", 0);
        var normalizedSourceCurrency = NormalizeCurrency(refundCurrency);
        var key = (idempotencyKey ?? string.Empty).Trim();
        if (normalizedSourceCurrency is null || !key.StartsWith("refund:", StringComparison.Ordinal)
            || key.Length is <= 7 or > 135)
            return WalletMovement.Failed("wallet.refund_currency_unverifiable", "مشخصات اعتبار بازپرداخت قابل‌تأیید نیست.", 0);

        try
        {
            return await MoveAsync(userId, refundAmount, WalletTransactionKind.Refund, reason, reference, key,
                true, cancellationToken, requireExactReplay: true, refundCurrency: normalizedSourceCurrency,
                paymentRefundId: paymentRefundId,
                paymentRefundAmount: refundAmount, paymentRefundCurrency: normalizedSourceCurrency);
        }
        catch (DbUpdateException)
        {
            // The global unique index serializes independent Loyalty writers. A matching winner may be
            // returned as the result of this same command; a conflicting winner is never treated as proof.
            var existing = await db.Set<WalletTransaction>().AsNoTracking()
                .Where(row => row.PaymentRefundId == paymentRefundId)
                .Select(row => new
                {
                    row.Id, row.UserId, row.Amount, row.Currency, row.Kind,
                    row.PaymentRefundAmount, row.PaymentRefundCurrency
                })
                .SingleOrDefaultAsync(cancellationToken);
            if (existing is null || existing.UserId != userId || existing.Kind != WalletTransactionKind.Refund
                || existing.PaymentRefundAmount != refundAmount
                || existing.PaymentRefundCurrency != normalizedSourceCurrency
                || existing.Currency is null
                || !TryConvertRefundAmount(refundAmount, normalizedSourceCurrency, existing.Currency, out var expectedAmount)
                || existing.Amount != expectedAmount)
                return WalletMovement.Failed("wallet.refund_identity_conflict", "شناسهٔ بازپرداخت با اعتبار دیگری تطبیق ندارد.", 0);

            var account = await db.Set<WalletAccount>().AsNoTracking()
                .SingleOrDefaultAsync(row => row.UserId == userId, cancellationToken);
            if (account is null || existing.Amount <= 0)
                return WalletMovement.Failed("wallet.refund_identity_conflict", "شناسهٔ بازپرداخت با اعتبار دیگری تطبیق ندارد.", 0);
            return WalletMovement.Ok(account.Balance);
        }
    }

    public async Task<PaymentRefundCreditEvidence?> FindAsync(Guid paymentRefundId,
        CancellationToken cancellationToken = default) =>
        await db.Set<WalletTransaction>().AsNoTracking()
            .Where(row => row.PaymentRefundId == paymentRefundId)
            .Select(row => new PaymentRefundCreditEvidence(paymentRefundId, row.Id, row.UserId,
                row.Amount, row.Currency, row.PaymentRefundAmount, row.PaymentRefundCurrency,
                row.Kind == WalletTransactionKind.Refund && row.Amount > 0 && row.Currency != null))
            .SingleOrDefaultAsync(cancellationToken);

    /// <summary>A credit the shop makes by hand. The ledger says so instead of calling it a refund.</summary>
    public async Task<WalletMovement> CreditManualAsync(Guid userId, decimal amount, string reason, string reference,
        string idempotencyKey, CancellationToken cancellationToken = default) =>
        await MoveAsync(userId, amount, WalletTransactionKind.ManualCredit, reason, reference, idempotencyKey, true,
            cancellationToken);

    public async Task<WalletMovement> DebitManualAsync(Guid userId, decimal amount, string reason, string reference,
        string idempotencyKey, CancellationToken cancellationToken = default) =>
        await MoveAsync(userId, amount, WalletTransactionKind.ManualDebit, reason, reference, idempotencyKey, false,
            cancellationToken);

    public async Task<WalletMovement> DebitAsync(Guid userId, decimal amount, string reason, string reference,
        string idempotencyKey, CancellationToken cancellationToken = default) =>
        await MoveAsync(userId, amount, WalletTransactionKind.OrderPayment, reason, reference, idempotencyKey, false,
            cancellationToken);

    public async Task<decimal> GetBalanceAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await db.Set<WalletAccount>().AsNoTracking()
            .Where(wallet => wallet.UserId == userId)
            .Select(wallet => wallet.Balance)
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<WalletMovement> MoveAsync(Guid userId, decimal amount, WalletTransactionKind kind,
        string reason, string reference, string idempotencyKey, bool isCredit, CancellationToken cancellationToken,
        bool requireExactReplay = false, string? refundCurrency = null, Guid? paymentRefundId = null,
        decimal? paymentRefundAmount = null, string? paymentRefundCurrency = null)
    {
        if (userId == Guid.Empty)
            return WalletMovement.Failed(ErrorCodes.RequestInvalid, "کیف پول به یک مشتری تعلق دارد.", 0);
        if (amount <= 0)
            return WalletMovement.Failed(ErrorCodes.RequestInvalid, "مبلغ باید بیشتر از صفر باشد.", 0);
        if (requireExactReplay && NormalizeCurrency(refundCurrency) is null)
            return WalletMovement.Failed("wallet.refund_currency_unverifiable", "واحد بازپرداخت قابل‌تأیید نیست.", 0);
        var key = (idempotencyKey ?? string.Empty).Trim();
        var validKey = requireExactReplay
            ? key.StartsWith("refund:", StringComparison.Ordinal) && key.Length is > 7 and <= 135
            : key.Length is > 0 and <= 128;
        if (!validKey)
            return WalletMovement.Failed(ErrorCodes.RequestInvalid, "کلید یکتاسازی الزامی و حداکثر ۱۲۸ کاراکتر است.", 0);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        if (paymentRefundId is { } refundId)
        {
            var prior = await db.Set<WalletTransaction>().AsNoTracking()
                .SingleOrDefaultAsync(row => row.PaymentRefundId == refundId, cancellationToken);
            if (prior is not null)
            {
                var matches = prior.UserId == userId && prior.Kind == WalletTransactionKind.Refund
                    && prior.PaymentRefundAmount == paymentRefundAmount
                    && prior.PaymentRefundCurrency == paymentRefundCurrency
                    && prior.Currency is not null
                    && TryConvertRefundAmount(paymentRefundAmount!.Value, paymentRefundCurrency!, prior.Currency,
                        out var expectedAmount)
                    && prior.Amount == expectedAmount;
                if (!matches)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return WalletMovement.Failed("wallet.refund_identity_conflict",
                        "شناسهٔ بازپرداخت با اعتبار دیگری تطبیق ندارد.", 0);
                }
                var balance = await CurrentBalanceAsync(prior.WalletId, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return WalletMovement.Ok(balance);
            }
        }

        if (requireExactReplay)
        {
            // A historical movement has no durable Payments obligation identity. Even an exact
            // match cannot prove that this new Payments refund is the liability it settled.
            var priorRefunds = await db.Set<WalletTransaction>().AsNoTracking()
                .Where(row => row.IdempotencyKey == key)
                .Take(2)
                .ToListAsync(cancellationToken);
            if (priorRefunds.Count > 0)
            {
                await transaction.RollbackAsync(cancellationToken);
                return WalletMovement.Failed("wallet.refund_prior_movement_unverified",
                    "بازپرداخت نیازمند پیگیری است.", 0);
            }
        }

        var wallet = await EnsureWalletAsync(userId, cancellationToken);
        var movementAmount = amount;
        if (requireExactReplay && !TryConvertRefundAmount(amount, refundCurrency!, wallet.Currency, out movementAmount))
        {
            await transaction.RollbackAsync(cancellationToken);
            return WalletMovement.Failed("wallet.refund_currency_unverifiable",
                "مبلغ بازپرداخت با دقت حساب کیف پول قابل ثبت نیست.", wallet.Balance);
        }

        // D-15: the same key returns the original result instead of moving the money twice.
        var previousMovement = requireExactReplay
            ? null
            : await db.Set<WalletTransaction>().AsNoTracking()
                .FirstOrDefaultAsync(row => row.WalletId == wallet.Id && row.IdempotencyKey == key, cancellationToken);
        if (previousMovement is not null)
        {
            await transaction.CommitAsync(cancellationToken);
            return WalletMovement.Ok(await CurrentBalanceAsync(wallet.Id, cancellationToken));
        }

        if (isCredit)
        {
            await db.Set<WalletAccount>().Where(account => account.Id == wallet.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(account => account.Balance,
                    account => account.Balance + movementAmount), cancellationToken);
        }
        else
        {
            // The condition is the guard: a debit only lands when the money is there.
            var affected = await db.Set<WalletAccount>()
                .Where(account => account.Id == wallet.Id && account.Balance >= amount)
                .ExecuteUpdateAsync(setters => setters.SetProperty(account => account.Balance,
                    account => account.Balance - amount), cancellationToken);
            if (affected == 0)
            {
                await transaction.RollbackAsync(cancellationToken);
                return WalletMovement.Failed(ErrorCodes.WalletInsufficientBalance, "موجودی کیف پول کافی نیست.",
                    await CurrentBalanceAsync(wallet.Id, cancellationToken));
            }
        }

        db.Set<WalletTransaction>().Add(WalletTransaction.Create(wallet.Id, userId,
            isCredit ? movementAmount : -movementAmount, kind, reason, reference, key, DateTimeOffset.UtcNow,
            wallet.Currency, paymentRefundId, paymentRefundAmount, paymentRefundCurrency));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return WalletMovement.Ok(await CurrentBalanceAsync(wallet.Id, cancellationToken));
    }

    private async Task<decimal> CurrentBalanceAsync(Guid walletId, CancellationToken cancellationToken) =>
        await db.Set<WalletAccount>().AsNoTracking()
            .Where(account => account.Id == walletId)
            .Select(account => account.Balance)
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<WalletAccount> EnsureWalletAsync(Guid userId, CancellationToken cancellationToken)
    {
        var wallet = await db.Set<WalletAccount>().AsNoTracking()
            .FirstOrDefaultAsync(account => account.UserId == userId, cancellationToken);
        if (wallet is not null) return wallet;

        var opened = WalletAccount.Open(userId, currency.Code, DateTimeOffset.UtcNow);
        db.Set<WalletAccount>().Add(opened);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return opened;
        }
        catch (DbUpdateException)
        {
            // Another request opened the same wallet first; the unique index on UserId decided it.
            db.Entry(opened).State = EntityState.Detached;
            return await db.Set<WalletAccount>().AsNoTracking()
                .FirstAsync(account => account.UserId == userId, cancellationToken);
        }
    }

    private static string? NormalizeCurrency(string? currency) => currency?.Trim().ToUpperInvariant() switch
    {
        "IRR" => "IRR",
        "TOM" => "TOM",
        _ => null
    };

    private static bool TryConvertRefundAmount(decimal amount, string sourceCurrency, string walletCurrency,
        out decimal converted)
    {
        converted = 0;
        var source = NormalizeCurrency(sourceCurrency);
        var target = NormalizeCurrency(walletCurrency);
        if (source is null || target is null) return false;

        converted = (source, target) switch
        {
            ("IRR", "IRR") or ("TOM", "TOM") => amount,
            ("IRR", "TOM") => amount / 10m,
            ("TOM", "IRR") => amount * 10m,
            _ => 0m
        };
        return converted > 0 && converted <= 9_999_999_999_999_999.99m
            && decimal.Round(converted, 2, MidpointRounding.ToEven) == converted;
    }
}
