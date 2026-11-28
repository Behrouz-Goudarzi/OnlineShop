using OnlineShop.Shared.Seedwork;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Loyalty.Domain.Wallets;

/// <summary>
/// One wallet per customer. The balance is a stored number so it can be moved with a conditional
/// update, and the append-only <see cref="WalletTransaction"/> rows are the evidence: the balance is
/// always the sum of its ledger, which the reconciliation query checks.
/// </summary>
public sealed class WalletAccount : AggregateRoot<Guid>
{
    private WalletAccount() : base(default) { Currency = "IRR"; }

    private WalletAccount(Guid id, Guid userId, string currency, DateTimeOffset now) : base(id)
    {
        UserId = userId;
        Currency = currency;
        CreatedAt = now;
    }

    public Guid UserId { get; private set; }
    public decimal Balance { get; private set; }
    public string Currency { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static WalletAccount Open(Guid userId, string currency, DateTimeOffset now)
    {
        if (userId == Guid.Empty) throw new ArgumentException("The owner is required.", nameof(userId));
        return new WalletAccount(Guid.NewGuid(), userId, currency, now);
    }

    /// <summary>Applies a credit the service has already written to the ledger.</summary>
    public void ApplyCredit(decimal amount)
    {
        if (amount <= 0) throw DomainException.Invalid(ErrorCodes.RequestInvalid, "مبلغ واریز باید بیشتر از صفر باشد.");
        Balance += amount;
    }

    /// <summary>
    /// Applies a debit the service has already reserved with a conditional update. The guard here is
    /// the second line of defence: a negative balance is never a valid state (D-36).
    /// </summary>
    public void ApplyDebit(decimal amount)
    {
        if (amount <= 0) throw DomainException.Invalid(ErrorCodes.RequestInvalid, "مبلغ برداشت باید بیشتر از صفر باشد.");
        if (Balance < amount)
            throw DomainException.Conflict(ErrorCodes.WalletInsufficientBalance, "موجودی کیف پول کافی نیست.");
        Balance -= amount;
    }
}
