using OnlineShop.Services.Loyalty.Domain.LoyaltyClub.Enumerations;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Loyalty.Domain.LoyaltyClub;

/// <summary>
/// The club membership of one customer: the points they hold and the tier those points and their
/// spend buy. Points are moved with a conditional update so two orders cannot spend the same points.
/// </summary>
public sealed class LoyaltyAccount : AggregateRoot<Guid>
{
    private LoyaltyAccount() : base(default) { }

    private LoyaltyAccount(Guid id, Guid userId, DateTimeOffset now) : base(id)
    {
        UserId = userId;
        Tier = LoyaltyTier.Bronze;
        UpdatedAt = now;
    }

    public Guid UserId { get; private set; }
    public int Points { get; private set; }
    /// <summary>Spend inside the tier window, in the display currency. Drives the tier.</summary>
    public decimal WindowSpend { get; private set; }
    public LoyaltyTier Tier { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static LoyaltyAccount Open(Guid userId, DateTimeOffset now)
    {
        if (userId == Guid.Empty) throw new ArgumentException("The owner is required.", nameof(userId));
        return new LoyaltyAccount(Guid.NewGuid(), userId, now);
    }

    public void ApplyEarn(int points, decimal spend, LoyaltyTier tier, DateTimeOffset now)
    {
        if (points <= 0) throw DomainException.Invalid(ErrorCodes.RequestInvalid, "امتیاز باید بیشتر از صفر باشد.");
        Points += points;
        WindowSpend += spend;
        Tier = tier;
        UpdatedAt = now;
    }

    public void ApplySpend(int points, DateTimeOffset now)
    {
        if (points <= 0) throw DomainException.Invalid(ErrorCodes.RequestInvalid, "امتیاز باید بیشتر از صفر باشد.");
        if (Points < points)
            throw DomainException.Conflict("loyalty.insufficient_points", "امتیاز باشگاه مشتریان کافی نیست.");
        Points -= points;
        UpdatedAt = now;
    }

    /// <summary>A clawback never takes the balance below zero: it takes what is left (D-07).</summary>
    public int ApplyClawback(int points, DateTimeOffset now)
    {
        if (points <= 0) return 0;
        var taken = Math.Min(points, Points);
        Points -= taken;
        UpdatedAt = now;
        return taken;
    }

    public void ApplyExpiry(int points, DateTimeOffset now)
    {
        var taken = Math.Min(points, Points);
        Points -= taken;
        UpdatedAt = now;
    }

    public void RecalculateTier(decimal windowSpend, IReadOnlyList<(decimal Threshold, LoyaltyTier Tier)> tiers)
    {
        var tier = LoyaltyTier.Bronze;
        foreach (var (threshold, candidate) in tiers.OrderBy(item => item.Threshold))
            if (windowSpend >= threshold) tier = candidate;
        Tier = tier;
        WindowSpend = windowSpend;
    }
}
