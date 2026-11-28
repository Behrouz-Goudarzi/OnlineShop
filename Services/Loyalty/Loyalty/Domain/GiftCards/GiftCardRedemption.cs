using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Loyalty.Domain.GiftCards;

/// <summary>One spend of one card on one order. The unique key makes a retried checkout harmless.</summary>
public sealed class GiftCardRedemption : Entity<Guid>
{
    private GiftCardRedemption() : base(default) { IdempotencyKey = string.Empty; }

    private GiftCardRedemption(Guid id, Guid giftCardId, Guid orderId, decimal amount, string idempotencyKey,
        DateTimeOffset now) : base(id)
    {
        GiftCardId = giftCardId;
        OrderId = orderId;
        Amount = amount;
        IdempotencyKey = idempotencyKey;
        CreatedAt = now;
    }

    public Guid GiftCardId { get; private set; }
    public Guid OrderId { get; private set; }
    public decimal Amount { get; private set; }
    public string IdempotencyKey { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static GiftCardRedemption Create(Guid giftCardId, Guid orderId, decimal amount, string idempotencyKey,
        DateTimeOffset now) => new(Guid.NewGuid(), giftCardId, orderId, amount, idempotencyKey, now);
}
