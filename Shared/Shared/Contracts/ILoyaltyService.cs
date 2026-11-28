namespace OnlineShop.Shared.Contracts;

/// <summary>Points earned on one paid order, and the tier the customer now sits in.</summary>
public sealed record LoyaltyAward(int Points, string Tier, int Balance);

/// <summary>
/// The club as Orders and Returns see it: earn on a paid order, take points back on a return, and
/// reward the referral when the invitee's first order is paid (D-31d).
/// </summary>
public interface ILoyaltyService
{
    Task<LoyaltyAward> EarnOnOrderAsync(Guid userId, Guid orderId, decimal paidAmount,
        CancellationToken cancellationToken = default);

    Task<int> ClawbackOnReturnAsync(Guid userId, Guid returnId, decimal refundedAmount,
        CancellationToken cancellationToken = default);

    Task RewardReferralAsync(Guid inviteeUserId, Guid orderId, CancellationToken cancellationToken = default);
}
