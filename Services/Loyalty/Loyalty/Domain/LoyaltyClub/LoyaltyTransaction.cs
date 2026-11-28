using OnlineShop.Services.Loyalty.Domain.LoyaltyClub.Enumerations;
using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Loyalty.Domain.LoyaltyClub;

/// <summary>One append-only movement of points, with the key that makes a retried event harmless.</summary>
public sealed class LoyaltyTransaction : Entity<Guid>
{
    private LoyaltyTransaction() : base(default) { Reference = string.Empty; IdempotencyKey = string.Empty; }

    private LoyaltyTransaction(Guid id, Guid accountId, Guid userId, int points, LoyaltyTransactionKind kind,
        string reference, string idempotencyKey, DateTimeOffset now) : base(id)
    {
        AccountId = accountId;
        UserId = userId;
        Points = points;
        Kind = kind;
        Reference = reference;
        IdempotencyKey = idempotencyKey;
        CreatedAt = now;
    }

    public Guid AccountId { get; private set; }
    public Guid UserId { get; private set; }
    /// <summary>Signed: earned is positive, spent or expired is negative.</summary>
    public int Points { get; private set; }
    public LoyaltyTransactionKind Kind { get; private set; }
    public string Reference { get; private set; }
    public string IdempotencyKey { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static LoyaltyTransaction Create(Guid accountId, Guid userId, int points, LoyaltyTransactionKind kind,
        string reference, string idempotencyKey, DateTimeOffset now) =>
        new(Guid.NewGuid(), accountId, userId, points, kind, reference, idempotencyKey, now);
}
