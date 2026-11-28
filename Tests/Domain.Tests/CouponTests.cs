using OnlineShop.Services.Promotions.Domain.Coupons;
using OnlineShop.Services.Promotions.Domain.Coupons.Enumerations;
using OnlineShop.Shared.Seedwork.Errors;
using Xunit;

namespace OnlineShop.Domain.Tests;

/// <summary>
/// Pending test IDs turned into real tests: S-CPN-01 (percentage clamp), S-CPN-02 (fixed amount
/// larger than the basket), S-CPN-03 (expiry), S-CPN-04 (global and per-user limits),
/// S-CPN-05 (minimum subtotal), S-CPN-06 (one coupon per order at the order aggregate),
/// S-CPN-07 (redemption is idempotent on repeat consume).
/// </summary>
public sealed class CouponTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

    private static Coupon Active(string code = "NOWRUZ", CouponKind kind = CouponKind.Percentage,
        decimal value = 10, decimal minimum = 0, int globalLimit = 0, int perUserLimit = 0,
        DateTimeOffset? startsAt = null, DateTimeOffset? endsAt = null)
    {
        var coupon = Coupon.Create(code, kind, value, minimum, startsAt ?? Now.AddDays(-1), endsAt,
            globalLimit, perUserLimit);
        coupon.Activate();
        return coupon;
    }

    [Theory]
    [InlineData(1_000_000, 10, 100_000)]
    [InlineData(99, 10, 10)]          // 9.9 rounds half-up to 10
    [InlineData(0, 10, 0)]
    [InlineData(1_000_000, 100, 1_000_000)] // 100% never exceeds the subtotal
    public void PercentageIsRoundedHalfUpAndClamped(decimal subtotal, decimal percent, decimal expected)
    {
        Assert.Equal(expected, CouponDiscount.Calculate(CouponKind.Percentage, percent, subtotal));
    }

    [Theory]
    [InlineData(500_000, 200_000, 200_000)]
    [InlineData(150_000, 200_000, 150_000)] // a fixed coupon never makes the total negative
    [InlineData(0, 200_000, 0)]
    public void FixedAmountNeverExceedsTheSubtotal(decimal subtotal, decimal amount, decimal expected)
    {
        Assert.Equal(expected, CouponDiscount.Calculate(CouponKind.FixedAmount, amount, subtotal));
    }

    [Fact]
    public void ExpiredCouponIsRejectedWithAReason()
    {
        var coupon = Active(endsAt: Now.AddMinutes(-1));

        var (ok, errorCode, reason) = coupon.CheckUsable(Now, 500_000, 0);

        Assert.False(ok);
        Assert.Equal(ErrorCodes.CouponInvalid, errorCode);
        Assert.Contains("منقضی", reason);
    }

    [Fact]
    public void CouponThatHasNotStartedIsRejected()
    {
        var coupon = Active(startsAt: Now.AddHours(1));

        var (ok, errorCode, _) = coupon.CheckUsable(Now, 500_000, 0);

        Assert.False(ok);
        Assert.Equal(ErrorCodes.CouponInvalid, errorCode);
    }

    [Fact]
    public void InactiveCouponIsRejected()
    {
        var coupon = Coupon.Create("DRAFT10", CouponKind.Percentage, 10, 0, Now.AddDays(-1));

        var (ok, errorCode, _) = coupon.CheckUsable(Now, 500_000, 0);

        Assert.False(ok);
        Assert.Equal(ErrorCodes.CouponInvalid, errorCode);
    }

    [Fact]
    public void GlobalLimitIsEnforced()
    {
        var coupon = Active(globalLimit: 1);
        coupon.MarkUsed();

        var (ok, errorCode, reason) = coupon.CheckUsable(Now, 500_000, 0);

        Assert.False(ok);
        Assert.Equal(ErrorCodes.CouponUsageLimit, errorCode);
        Assert.Contains("تمام شده", reason);
    }

    [Fact]
    public void PerUserLimitIsEnforced()
    {
        var coupon = Active(perUserLimit: 2);

        Assert.True(coupon.CheckUsable(Now, 500_000, 1).Ok);
        var (ok, errorCode, _) = coupon.CheckUsable(Now, 500_000, 2);

        Assert.False(ok);
        Assert.Equal(ErrorCodes.CouponUsageLimit, errorCode);
    }

    [Fact]
    public void ZeroLimitsMeanUnlimited()
    {
        var coupon = Active();
        coupon.MarkUsed();

        Assert.True(coupon.CheckUsable(Now, 500_000, 50).Ok);
    }

    [Fact]
    public void MinimumSubtotalIsEnforced()
    {
        var coupon = Active(minimum: 1_000_000);

        Assert.False(coupon.CheckUsable(Now, 999_999, 0).Ok);
        Assert.True(coupon.CheckUsable(Now, 1_000_000, 0).Ok);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    public void PercentageOutOfRangeIsRejectedAtCreation(decimal value)
    {
        var error = Assert.Throws<DomainException>(() =>
            Coupon.Create("BAD", CouponKind.Percentage, value, 0, Now));

        Assert.Equal(ErrorCodes.CouponInvalid, error.Code);
    }

    [Fact]
    public void FixedAmountMustBePositive()
    {
        var error = Assert.Throws<DomainException>(() =>
            Coupon.Create("BAD", CouponKind.FixedAmount, 0, 0, Now));

        Assert.Equal(ErrorCodes.CouponInvalid, error.Code);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("this-code-is-longer-than-thirty-two-characters")]
    [InlineData("BAD CODE")]
    [InlineData("BAD$CODE")]
    public void CodeShapeIsValidated(string code)
    {
        var error = Assert.Throws<DomainException>(() =>
            Coupon.Create(code, CouponKind.Percentage, 10, 0, Now));

        Assert.Equal(ErrorCodes.CouponInvalid, error.Code);
    }

    [Fact]
    public void CodeIsTrimmedAndUpperCased()
    {
        var coupon = Coupon.Create("  nowruz-1405_1 ", CouponKind.Percentage, 10, 0, Now);

        Assert.Equal("NOWRUZ-1405_1", coupon.Code);
    }

    [Fact]
    public void EndMustBeAfterStart()
    {
        var error = Assert.Throws<DomainException>(() =>
            Coupon.Create("BAD", CouponKind.Percentage, 10, 0, Now, Now.AddMinutes(-1)));

        Assert.Equal(ErrorCodes.CouponInvalid, error.Code);
    }

    [Fact]
    public void NewCouponStartsAsDraft()
    {
        var coupon = Coupon.Create("NEW10", CouponKind.Percentage, 10, 0, Now);

        Assert.Equal(CouponStatus.Draft, coupon.Status);
        Assert.Equal(0, coupon.UsedCount);
    }

    [Fact]
    public void ArchivedCouponCannotBeEditedOrReactivated()
    {
        var coupon = Active();
        coupon.Archive();

        Assert.Equal(CouponStatus.Archived, coupon.Status);
        Assert.Throws<DomainException>(() =>
            coupon.Update(CouponKind.Percentage, 20, 0, Now.AddDays(-1), null, 0, 0, false));
        Assert.Throws<DomainException>(coupon.Activate);
    }

    [Fact]
    public void RedemptionConsumeIsIdempotent()
    {
        var redemption = CouponRedemption.Reserve(
            OnlineShop.Services.Promotions.Domain.Coupons.StronglyTypeds.CouponId.New(),
            "NOWRUZ", Guid.NewGuid(), Guid.NewGuid(), 50_000);

        Assert.Equal(RedemptionStatus.Reserved, redemption.Status);
        Assert.True(redemption.Consume());
        Assert.False(redemption.Consume());
        Assert.Equal(RedemptionStatus.Consumed, redemption.Status);
    }

    [Fact]
    public void ReleasedRedemptionCannotBeConsumed()
    {
        var redemption = CouponRedemption.Reserve(
            OnlineShop.Services.Promotions.Domain.Coupons.StronglyTypeds.CouponId.New(),
            "NOWRUZ", Guid.NewGuid(), null, 50_000);

        redemption.Release("order-expired");

        Assert.False(redemption.Consume());
        Assert.Equal(RedemptionStatus.Released, redemption.Status);
        Assert.Equal("order-expired", redemption.ReleaseReason);
    }

    [Fact]
    public void ConsumedRedemptionIsNotReleased()
    {
        var redemption = CouponRedemption.Reserve(
            OnlineShop.Services.Promotions.Domain.Coupons.StronglyTypeds.CouponId.New(),
            "NOWRUZ", Guid.NewGuid(), null, 50_000);

        redemption.Consume();
        redemption.Release("late-cancel");

        Assert.Equal(RedemptionStatus.Consumed, redemption.Status);
    }
}
