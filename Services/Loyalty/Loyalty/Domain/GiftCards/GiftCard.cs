using OnlineShop.Services.Loyalty.Domain.GiftCards.Enumerations;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Loyalty.Domain.GiftCards;

/// <summary>
/// A prepaid card. The balance is moved with a conditional update so two orders cannot both spend
/// the last Rial of one card (D-37); <see cref="EnsureSpendable"/> is the rule the service asks
/// before it tries.
/// </summary>
public sealed class GiftCard : AggregateRoot<Guid>
{
    private GiftCard() : base(default) { Code = string.Empty; Currency = "IRR"; }

    private GiftCard(Guid id, string code, decimal amount, string currency, DateTimeOffset? expiresAt,
        DateTimeOffset now) : base(id)
    {
        Code = Normalize(code);
        InitialAmount = amount;
        Balance = amount;
        Currency = currency;
        ExpiresAt = expiresAt;
        Status = GiftCardStatus.Active;
        CreatedAt = now;
    }

    public string Code { get; private set; }
    public decimal InitialAmount { get; private set; }
    public decimal Balance { get; private set; }
    public string Currency { get; private set; }
    public DateTimeOffset? ExpiresAt { get; private set; }
    public GiftCardStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static GiftCard Issue(string code, decimal amount, string currency, DateTimeOffset? expiresAt,
        DateTimeOffset now)
    {
        if (amount <= 0) throw DomainException.Invalid(ErrorCodes.RequestInvalid, "مبلغ کارت هدیه باید بیشتر از صفر باشد.");
        if (expiresAt is { } expiry && expiry <= now)
            throw DomainException.Invalid(ErrorCodes.RequestInvalid, "تاریخ انقضای کارت هدیه باید در آینده باشد.");
        return new GiftCard(Guid.NewGuid(), code, amount, currency, expiresAt, now);
    }

    /// <summary>A code is compared without spaces and in upper case, so a typed code always matches.</summary>
    public static string Normalize(string? code) => (code ?? string.Empty).Trim().Replace(" ", string.Empty).ToUpperInvariant();

    public void EnsureSpendable(DateTimeOffset now)
    {
        if (Status == GiftCardStatus.Disabled)
            throw DomainException.Conflict("giftcard.disabled", "این کارت هدیه غیرفعال شده است.");
        if (Status == GiftCardStatus.Expired || (ExpiresAt is { } expiry && expiry <= now))
            throw DomainException.Conflict("giftcard.expired", "این کارت هدیه منقضی شده است.");
        if (Balance <= 0)
            throw DomainException.Conflict(ErrorCodes.WalletInsufficientBalance, "موجودی کارت هدیه کافی نیست.");
    }

    public void ApplySpend(decimal amount)
    {
        if (amount <= 0) throw DomainException.Invalid(ErrorCodes.RequestInvalid, "مبلغ استفاده از کارت باید بیشتر از صفر باشد.");
        if (Balance < amount)
            throw DomainException.Conflict(ErrorCodes.WalletInsufficientBalance, "موجودی کارت هدیه کافی نیست.");
        Balance -= amount;
        if (Balance == 0) Status = GiftCardStatus.Exhausted;
    }

    public void Disable() => Status = GiftCardStatus.Disabled;

    public void Enable(DateTimeOffset now)
    {
        if (ExpiresAt is { } expiry && expiry <= now) Status = GiftCardStatus.Expired;
        else Status = Balance > 0 ? GiftCardStatus.Active : GiftCardStatus.Exhausted;
    }
}
