namespace OnlineShop.Services.Promotions.Domain.Coupons;

using OnlineShop.Services.Promotions.Domain.Coupons.Enumerations;

/// <summary>
/// The one rule for what a coupon is worth. Rounding matches the pricing engine (whole Rial,
/// half-up) and the discount is always clamped to the subtotal, so a coupon can never make a
/// total negative (D-02).
/// </summary>
public static class CouponDiscount
{
    public static decimal Calculate(CouponKind kind, decimal value, decimal subtotal)
    {
        if (subtotal <= 0 || value <= 0) return 0;
        var raw = kind == CouponKind.Percentage
            ? subtotal * value / 100m
            : value;
        var rounded = decimal.Round(raw, 0, MidpointRounding.AwayFromZero);
        return rounded >= subtotal ? subtotal : rounded;
    }
}
