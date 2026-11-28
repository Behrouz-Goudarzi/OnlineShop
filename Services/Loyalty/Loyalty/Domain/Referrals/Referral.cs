using OnlineShop.Services.Loyalty.Domain.Referrals.Enumerations;
using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Loyalty.Domain.Referrals;

/// <summary>
/// One invitee joined through one code. The invitee is unique, so a second claim from the same
/// account is refused instead of paying a second reward.
/// </summary>
public sealed class Referral : Entity<Guid>
{
    private Referral() : base(default) { }

    private Referral(Guid id, Guid referralCodeId, Guid inviterUserId, Guid inviteeUserId,
        ReferralStatus status, DateTimeOffset now) : base(id)
    {
        ReferralCodeId = referralCodeId;
        InviterUserId = inviterUserId;
        InviteeUserId = inviteeUserId;
        Status = status;
        CreatedAt = now;
    }

    public Guid ReferralCodeId { get; private set; }
    public Guid InviterUserId { get; private set; }
    public Guid InviteeUserId { get; private set; }
    public ReferralStatus Status { get; private set; }
    public int InviterPoints { get; private set; }
    public int InviteePoints { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? RewardedAt { get; private set; }

    public static Referral Create(Guid referralCodeId, Guid inviterUserId, Guid inviteeUserId,
        ReferralStatus status, DateTimeOffset now) =>
        new(Guid.NewGuid(), referralCodeId, inviterUserId, inviteeUserId, status, now);

    public void Reward(int inviterPoints, int inviteePoints, DateTimeOffset now)
    {
        InviterPoints = inviterPoints;
        InviteePoints = inviteePoints;
        Status = ReferralStatus.Rewarded;
        RewardedAt = now;
    }

    public void Reject() => Status = ReferralStatus.Rejected;
}
