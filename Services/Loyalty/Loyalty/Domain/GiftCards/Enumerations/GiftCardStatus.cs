namespace OnlineShop.Services.Loyalty.Domain.GiftCards.Enumerations;

public enum GiftCardStatus
{
    Active = 1,
    /// <summary>Balance reached zero.</summary>
    Exhausted = 2,
    /// <summary>Past its expiry date; the remaining balance is no longer spendable.</summary>
    Expired = 3,
    /// <summary>Switched off by the shop.</summary>
    Disabled = 4
}
