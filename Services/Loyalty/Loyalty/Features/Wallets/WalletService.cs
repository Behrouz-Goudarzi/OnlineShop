using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Loyalty.Domain.Wallets;
using OnlineShop.Services.Loyalty.Domain.Wallets.Enumerations;
using OnlineShop.Services.Loyalty.Persistence;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Errors;
using OnlineShop.Shared.Seedwork.ValueObjects;

namespace OnlineShop.Services.Loyalty.Features.Wallets;

/// <summary>
/// The only place a wallet balance moves. Every movement is a conditional update plus an append-only
/// row inside one database transaction, so a retried refund writes one row and a debit can never take
/// the balance below zero (D-36).
/// </summary>
internal sealed class WalletService(LoyaltyDbContext db, Currency currency) : IWalletService
{
    public async Task<WalletMovement> CreditAsync(Guid userId, decimal amount, string reason, string reference,
        string idempotencyKey, CancellationToken cancellationToken = default) =>
        await MoveAsync(userId, amount, WalletTransactionKind.Refund, reason, reference, idempotencyKey, true,
            cancellationToken);

    public async Task<WalletMovement> CreditRefundAsync(Guid userId, decimal amount, string reason, string reference,
        string idempotencyKey, CancellationToken cancellationToken = default) =>
        await MoveAsync(userId, amount, WalletTransactionKind.Refund, reason, reference, idempotencyKey, true,
            cancellationToken, requireExactReplay: true);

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
        bool requireExactReplay = false)
    {
        if (userId == Guid.Empty)
            return WalletMovement.Failed(ErrorCodes.RequestInvalid, "کیف پول به یک مشتری تعلق دارد.", 0);
        if (amount <= 0)
            return WalletMovement.Failed(ErrorCodes.RequestInvalid, "مبلغ باید بیشتر از صفر باشد.", 0);
        var key = (idempotencyKey ?? string.Empty).Trim();
        if (key.Length is 0 or > 128)
            return WalletMovement.Failed(ErrorCodes.RequestInvalid, "کلید یکتاسازی الزامی و حداکثر ۱۲۸ کاراکتر است.", 0);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        if (requireExactReplay)
        {
            // Refund keys identify one financial instruction across wallets, so a movement under
            // another owner or with different facts is a conflict, never proof of this refund.
            var priorRefund = await db.Set<WalletTransaction>().AsNoTracking()
                .FirstOrDefaultAsync(row => row.IdempotencyKey == key, cancellationToken);
            if (priorRefund is not null)
            {
                var matches = priorRefund.UserId == userId && priorRefund.Amount == amount &&
                              priorRefund.Kind == kind && priorRefund.Reference == reference &&
                              priorRefund.IdempotencyKey == key;
                var priorBalance = await CurrentBalanceAsync(priorRefund.WalletId, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return matches
                    ? WalletMovement.Ok(priorBalance)
                    : WalletMovement.Failed("wallet.idempotency_conflict",
                        "گردش قبلی با مشخصات این بازپرداخت یکسان نیست؛ بازپرداخت نیازمند پیگیری است.",
                        priorBalance);
            }
        }

        var wallet = await EnsureWalletAsync(userId, cancellationToken);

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
                    account => account.Balance + amount), cancellationToken);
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
            isCredit ? amount : -amount, kind, reason, reference, key, DateTimeOffset.UtcNow));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return WalletMovement.Ok(await CurrentBalanceAsync(wallet.Id, cancellationToken));
    }

    private async Task<decimal> CurrentBalanceAsync(Guid walletId, CancellationToken cancellationToken) =>
        await db.Set<WalletAccount>().AsNoTracking()
            .Where(account => account.Id == walletId)
            .Select(account => account.Balance)
            .FirstAsync(cancellationToken);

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
}
