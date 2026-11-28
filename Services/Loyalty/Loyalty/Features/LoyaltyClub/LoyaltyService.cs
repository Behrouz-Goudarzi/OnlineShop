using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Loyalty.Domain.LoyaltyClub;
using OnlineShop.Services.Loyalty.Domain.LoyaltyClub.Enumerations;
using OnlineShop.Services.Loyalty.Domain.Referrals;
using OnlineShop.Services.Loyalty.Domain.Referrals.Enumerations;
using OnlineShop.Services.Loyalty.Persistence;
using OnlineShop.Shared.Contracts;
using Microsoft.Extensions.Options;

namespace OnlineShop.Services.Loyalty.Features.LoyaltyClub;

/// <summary>
/// The club: earn points on a paid order, take them back on a return, and pay the referral reward on
/// the invitee's first paid order. Every movement carries a key so a repeated event writes one row.
/// </summary>
internal sealed class LoyaltyService(LoyaltyDbContext db, IOptions<LoyaltyOptions> options) : ILoyaltyService
{
    private LoyaltyOptions Settings => options.Value;

    public async Task<LoyaltyAward> EarnOnOrderAsync(Guid userId, Guid orderId, decimal paidAmount,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty || paidAmount <= 0) return new LoyaltyAward(0, LoyaltyTier.Bronze.ToString(), 0);

        var key = $"order:{orderId}";
        var account = await EnsureAccountAsync(userId, cancellationToken);
        var replay = await db.Set<LoyaltyTransaction>().AsNoTracking()
            .FirstOrDefaultAsync(row => row.IdempotencyKey == key, cancellationToken);
        if (replay is not null)
            return new LoyaltyAward(replay.Points, account.Tier.ToString(), account.Points);

        var points = (int)Math.Floor(paidAmount / 1000m * Settings.PointsPerThousand);
        if (points <= 0) return new LoyaltyAward(0, account.Tier.ToString(), account.Points);

        var now = DateTimeOffset.UtcNow;
        var tiers = TierTable();
        account.RecalculateTier(account.WindowSpend + paidAmount, tiers);
        account.ApplyEarn(points, paidAmount, account.Tier, now);
        db.Set<LoyaltyTransaction>().Add(LoyaltyTransaction.Create(account.Id, userId, points,
            LoyaltyTransactionKind.Earn, $"order:{orderId}", key, now));
        await db.SaveChangesAsync(cancellationToken);
        return new LoyaltyAward(points, account.Tier.ToString(), account.Points);
    }

    public async Task<int> ClawbackOnReturnAsync(Guid userId, Guid returnId, decimal refundedAmount,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty || refundedAmount <= 0) return 0;
        var key = $"return:{returnId}";
        var account = await db.Set<LoyaltyAccount>().FirstOrDefaultAsync(row => row.UserId == userId, cancellationToken);
        if (account is null) return 0;
        if (await db.Set<LoyaltyTransaction>().AsNoTracking()
                .AnyAsync(row => row.IdempotencyKey == key, cancellationToken)) return 0;

        var points = (int)Math.Floor(refundedAmount / 1000m * Settings.PointsPerThousand);
        if (points <= 0) return 0;
        var now = DateTimeOffset.UtcNow;
        var taken = account.ApplyClawback(points, now);
        if (taken <= 0) return 0;
        db.Set<LoyaltyTransaction>().Add(LoyaltyTransaction.Create(account.Id, userId, -taken,
            LoyaltyTransactionKind.Clawback, $"return:{returnId}", key, now));
        await db.SaveChangesAsync(cancellationToken);
        return taken;
    }

    public async Task RewardReferralAsync(Guid inviteeUserId, Guid orderId, CancellationToken cancellationToken = default)
    {
        if (inviteeUserId == Guid.Empty) return;
        var referral = await db.Set<Referral>()
            .FirstOrDefaultAsync(row => row.InviteeUserId == inviteeUserId
                                        && row.Status == ReferralStatus.Pending, cancellationToken);
        if (referral is null) return;

        var now = DateTimeOffset.UtcNow;
        referral.Reward(Settings.ReferralInviterPoints, Settings.ReferralInviteePoints, now);
        await CreditPointsAsync(referral.InviterUserId, Settings.ReferralInviterPoints,
            $"referral:{referral.Id}:inviter", now, cancellationToken);
        await CreditPointsAsync(referral.InviteeUserId, Settings.ReferralInviteePoints,
            $"referral:{referral.Id}:invitee", now, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task CreditPointsAsync(Guid userId, int points, string key, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (points <= 0) return;
        if (await db.Set<LoyaltyTransaction>().AsNoTracking()
                .AnyAsync(row => row.IdempotencyKey == key, cancellationToken)) return;
        var account = await EnsureAccountAsync(userId, cancellationToken);
        account.ApplyEarn(points, 0, account.Tier, now);
        db.Set<LoyaltyTransaction>().Add(LoyaltyTransaction.Create(account.Id, userId, points,
            LoyaltyTransactionKind.Earn, key, key, now));
    }

    internal async Task<LoyaltyAccount> EnsureAccountAsync(Guid userId, CancellationToken cancellationToken)
    {
        var account = await db.Set<LoyaltyAccount>().FirstOrDefaultAsync(row => row.UserId == userId, cancellationToken);
        if (account is not null) return account;
        account = LoyaltyAccount.Open(userId, DateTimeOffset.UtcNow);
        db.Set<LoyaltyAccount>().Add(account);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return account;
        }
        catch (DbUpdateException)
        {
            db.Entry(account).State = EntityState.Detached;
            return await db.Set<LoyaltyAccount>().FirstAsync(row => row.UserId == userId, cancellationToken);
        }
    }

    internal List<(decimal Threshold, LoyaltyTier Tier)> TierTable() =>
    [
        (0m, LoyaltyTier.Bronze),
        (Settings.SilverThreshold, LoyaltyTier.Silver),
        (Settings.GoldThreshold, LoyaltyTier.Gold),
        (Settings.PlatinumThreshold, LoyaltyTier.Platinum)
    ];
}
