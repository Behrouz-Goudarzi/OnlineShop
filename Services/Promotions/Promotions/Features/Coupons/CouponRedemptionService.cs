using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Promotions.Domain.Coupons;
using OnlineShop.Services.Promotions.Domain.Coupons.Enumerations;
using OnlineShop.Services.Promotions.Persistence;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Promotions.Features.Coupons;

/// <summary>
/// Implements <see cref="ICouponService"/>. Usage is counted with a conditional UPDATE
/// (<c>WHERE UsedCount &lt; GlobalLimit</c>) and the affected row count decides the winner, so a
/// global limit cannot be exceeded by two concurrent payments (D-10).
/// </summary>
internal sealed class CouponRedemptionService(IPromotionsDbContext db) : ICouponService
{
    public async Task<CouponValidation> ValidateAsync(string code, decimal subtotal, Guid? customerId,
        CancellationToken cancellationToken = default)
    {
        var normalized = (code ?? string.Empty).Trim().ToUpperInvariant();
        if (normalized.Length == 0)
            return CouponValidation.Invalid(ErrorCodes.CouponInvalid, "کد تخفیف را وارد کنید.");

        var coupon = await db.Query<Coupon>().FirstOrDefaultAsync(item => item.Code == normalized, cancellationToken);
        if (coupon is null)
            return CouponValidation.Invalid(ErrorCodes.CouponInvalid, "این کد تخفیف وجود ندارد.");

        var userRedemptions = customerId is null
            ? 0
            : await db.Query<CouponRedemption>()
                .CountAsync(item => item.CouponId == coupon.Id
                    && item.CustomerId == customerId
                    && item.Status != RedemptionStatus.Released, cancellationToken);

        var (ok, errorCode, reason) = coupon.CheckUsable(DateTimeOffset.UtcNow, subtotal, userRedemptions);
        if (!ok) return CouponValidation.Invalid(errorCode!, reason!);

        return new CouponValidation(true, coupon.Id.Value, coupon.Code, coupon.DiscountFor(subtotal));
    }

    public async Task ReserveAsync(Guid couponId, Guid orderId, Guid? customerId, decimal amount,
        CancellationToken cancellationToken = default)
    {
        var coupon = await db.Query<Coupon>().FirstOrDefaultAsync(item => item.Id == new Domain.Coupons.StronglyTypeds.CouponId(couponId), cancellationToken)
            ?? throw DomainException.Invalid(ErrorCodes.CouponInvalid, "این کد تخفیف وجود ندارد.");

        var exists = await db.Query<CouponRedemption>()
            .AnyAsync(item => item.OrderId == orderId, cancellationToken);
        if (exists) return;

        db.Set<CouponRedemption>().Add(
            CouponRedemption.Reserve(coupon.Id, coupon.Code, orderId, customerId, amount));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // The unique (coupon, order) index won the race: the redemption already exists.
        }
    }

    public async Task<bool> ConsumeAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var redemption = await db.Set<CouponRedemption>()
            .FirstOrDefaultAsync(item => item.OrderId == orderId, cancellationToken);
        if (redemption is null) return true;
        if (redemption.Status == RedemptionStatus.Consumed) return true;
        if (redemption.Status == RedemptionStatus.Released) return false;

        // Race-safe usage counter: the WHERE clause is the limit check.
        var affected = await db.Set<Coupon>()
            .Where(coupon => coupon.Id == redemption.CouponId
                && (coupon.GlobalLimit == 0 || coupon.UsedCount < coupon.GlobalLimit))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(coupon => coupon.UsedCount, coupon => coupon.UsedCount + 1)
                .SetProperty(coupon => coupon.UpdatedAt, DateTimeOffset.UtcNow), cancellationToken);

        if (affected == 0)
        {
            redemption.Release("usage-limit");
            await db.SaveChangesAsync(cancellationToken);
            return false;
        }

        redemption.Consume();
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task ReleaseAsync(Guid orderId, string reason, CancellationToken cancellationToken = default)
    {
        var redemption = await db.Set<CouponRedemption>()
            .FirstOrDefaultAsync(item => item.OrderId == orderId, cancellationToken);
        if (redemption is null) return;
        redemption.Release(reason);
        await db.SaveChangesAsync(cancellationToken);
    }
}
