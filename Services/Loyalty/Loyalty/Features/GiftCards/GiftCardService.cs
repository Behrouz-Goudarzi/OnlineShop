using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Loyalty.Domain.GiftCards;
using OnlineShop.Services.Loyalty.Persistence;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Loyalty.Features.GiftCards;

internal sealed record GiftCardSpend(bool Succeeded, decimal Balance, string? ErrorCode, string? Message);

/// <summary>
/// Issuing and spending gift cards. A spend is a conditional update on the balance, so two orders
/// that race for the last Rial of one card cannot both succeed (D-37).
/// </summary>
internal sealed class GiftCardService(LoyaltyDbContext db) : IGiftCardReader
{
    public async Task<GiftCardSnapshot?> FindAsync(string code, CancellationToken cancellationToken = default)
    {
        var normalized = GiftCard.Normalize(code);
        if (normalized.Length == 0) return null;
        var card = await db.Set<GiftCard>().AsNoTracking()
            .FirstOrDefaultAsync(item => item.Code == normalized, cancellationToken);
        if (card is null) return null;
        var now = DateTimeOffset.UtcNow;
        var spendable = card.Status is Domain.GiftCards.Enumerations.GiftCardStatus.Active
                        && card.Balance > 0
                        && (card.ExpiresAt is null || card.ExpiresAt > now);
        return new GiftCardSnapshot(card.Id, card.Code, card.Balance, card.Currency, spendable,
            card.Status.ToString(), card.ExpiresAt);
    }

    public async Task<GiftCardSpend> SpendAsync(Guid cardId, Guid orderId, decimal amount, string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        if (amount <= 0)
            return new GiftCardSpend(false, 0, ErrorCodes.RequestInvalid, "مبلغ استفاده باید بیشتر از صفر باشد.");
        var key = (idempotencyKey ?? string.Empty).Trim();
        if (key.Length is 0 or > 128)
            return new GiftCardSpend(false, 0, ErrorCodes.RequestInvalid, "کلید یکتاسازی الزامی است.");

        var card = await db.Set<GiftCard>().AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == cardId, cancellationToken);
        if (card is null) return new GiftCardSpend(false, 0, "giftcard.not_found", "کارت هدیه پیدا نشد.");

        var now = DateTimeOffset.UtcNow;
        try
        {
            card.EnsureSpendable(now);
        }
        catch (DomainException exception)
        {
            return new GiftCardSpend(false, card.Balance, exception.Code, exception.Message);
        }

        var replay = await db.Set<GiftCardRedemption>().AsNoTracking()
            .FirstOrDefaultAsync(row => row.IdempotencyKey == key, cancellationToken);
        if (replay is not null) return new GiftCardSpend(true, card.Balance, null, null);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var affected = await db.Set<GiftCard>()
            .Where(item => item.Id == cardId && item.Balance >= amount
                           && item.Status == Domain.GiftCards.Enumerations.GiftCardStatus.Active)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.Balance, item => item.Balance - amount),
                cancellationToken);
        if (affected == 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            var current = await db.Set<GiftCard>().AsNoTracking()
                .Where(item => item.Id == cardId).Select(item => item.Balance).FirstOrDefaultAsync(cancellationToken);
            return new GiftCardSpend(false, current, ErrorCodes.WalletInsufficientBalance,
                "موجودی کارت هدیه کافی نیست.");
        }

        db.Set<GiftCardRedemption>().Add(GiftCardRedemption.Create(cardId, orderId, amount, key, now));
        await db.SaveChangesAsync(cancellationToken);
        // A card that reached zero is marked so the list reads the truth without a recompute.
        await db.Set<GiftCard>().Where(item => item.Id == cardId && item.Balance == 0)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.Status,
                Domain.GiftCards.Enumerations.GiftCardStatus.Exhausted), cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var balance = await db.Set<GiftCard>().AsNoTracking()
            .Where(item => item.Id == cardId).Select(item => item.Balance).FirstAsync(cancellationToken);
        return new GiftCardSpend(true, balance, null, null);
    }
}
