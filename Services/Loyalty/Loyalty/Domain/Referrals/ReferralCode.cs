using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Loyalty.Domain.Referrals;

/// <summary>One shareable code per customer. The code is unique and the owner is unique.</summary>
public sealed class ReferralCode : Entity<Guid>
{
    private ReferralCode() : base(default) { Code = string.Empty; }

    private ReferralCode(Guid id, Guid userId, string code, DateTimeOffset now) : base(id)
    {
        UserId = userId;
        Code = code;
        CreatedAt = now;
    }

    public Guid UserId { get; private set; }
    public string Code { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static ReferralCode Create(Guid userId, string code, DateTimeOffset now) =>
        new(Guid.NewGuid(), userId, code.Trim().ToUpperInvariant(), now);
}
