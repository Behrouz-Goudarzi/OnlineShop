namespace OnlineShop.Services.Loyalty.Domain.Referrals.Enumerations;

public enum ReferralStatus
{
    /// <summary>The invitee joined but has not paid an order yet.</summary>
    Pending = 1,
    /// <summary>The first paid order happened and both sides were rewarded.</summary>
    Rewarded = 2,
    /// <summary>Self-referral or a duplicate account; nothing is paid out.</summary>
    Rejected = 3
}
