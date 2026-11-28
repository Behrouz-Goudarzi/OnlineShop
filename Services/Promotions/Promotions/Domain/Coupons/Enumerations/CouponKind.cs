namespace OnlineShop.Services.Promotions.Domain.Coupons.Enumerations;

public enum CouponKind
{
    Percentage = 1,
    FixedAmount = 2
}

public enum CouponStatus
{
    Draft = 1,
    Active = 2,
    Disabled = 3,
    Archived = 4
}

public enum RedemptionStatus
{
    Reserved = 1,
    Consumed = 2,
    Released = 3
}
