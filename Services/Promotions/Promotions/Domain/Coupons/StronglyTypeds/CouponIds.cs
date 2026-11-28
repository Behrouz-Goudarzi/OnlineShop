using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Promotions.Domain.Coupons.StronglyTypeds;

public readonly record struct CouponId(Guid Value) : IStronglyTypedId<Guid>
{
    public static CouponId New() => new(Guid.NewGuid());
    public static CouponId From(Guid value) => new(value);
    public static CouponId Empty => new(Guid.Empty);
    public bool IsEmpty => Value == Guid.Empty;
}

public readonly record struct CouponRedemptionId(Guid Value) : IStronglyTypedId<Guid>
{
    public static CouponRedemptionId New() => new(Guid.NewGuid());
    public static CouponRedemptionId From(Guid value) => new(value);
    public static CouponRedemptionId Empty => new(Guid.Empty);
    public bool IsEmpty => Value == Guid.Empty;
}
