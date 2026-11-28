using OnlineShop.Services.Promotions.Domain.Coupons.Enumerations;
using OnlineShop.Services.Promotions.Domain.Coupons.StronglyTypeds;
using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Promotions.Domain.Coupons;

/// <summary>
/// One coupon used on one order. The unique index on (CouponId, OrderId) is what makes a repeated
/// callback or a retried order creation idempotent (D-15).
/// </summary>
public sealed class CouponRedemption : Entity<CouponRedemptionId>
{
    private CouponRedemption() : base(CouponRedemptionId.Empty) { Code = string.Empty; }

    private CouponRedemption(CouponRedemptionId id, CouponId couponId, string code, Guid orderId,
        Guid? customerId, decimal amount) : base(id)
    {
        CouponId = couponId;
        Code = code;
        OrderId = orderId;
        CustomerId = customerId;
        Amount = amount;
        Status = RedemptionStatus.Reserved;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public CouponId CouponId { get; private set; }
    public string Code { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid? CustomerId { get; private set; }
    public decimal Amount { get; private set; }
    public RedemptionStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? SettledAt { get; private set; }
    public string? ReleaseReason { get; private set; }

    public static CouponRedemption Reserve(CouponId couponId, string code, Guid orderId, Guid? customerId, decimal amount)
    {
        if (orderId == Guid.Empty) throw new ArgumentException("orderId is required", nameof(orderId));
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        return new CouponRedemption(CouponRedemptionId.New(), couponId, code, orderId, customerId, amount);
    }

    public bool Consume()
    {
        if (Status == RedemptionStatus.Consumed) return false;
        if (Status == RedemptionStatus.Released) return false;
        Status = RedemptionStatus.Consumed;
        SettledAt = DateTimeOffset.UtcNow;
        return true;
    }

    public void Release(string reason)
    {
        if (Status == RedemptionStatus.Consumed) return;
        Status = RedemptionStatus.Released;
        ReleaseReason = string.IsNullOrWhiteSpace(reason) ? "released" : reason.Trim();
        SettledAt = DateTimeOffset.UtcNow;
    }
}
