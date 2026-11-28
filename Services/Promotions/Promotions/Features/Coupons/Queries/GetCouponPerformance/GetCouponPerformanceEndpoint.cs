using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Promotions.Domain.Coupons;
using OnlineShop.Services.Promotions.Domain.Coupons.Enumerations;
using OnlineShop.Services.Promotions.Domain.Coupons.StronglyTypeds;
using OnlineShop.Services.Promotions.Persistence;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Promotions.Features.Coupons.Queries.GetCouponPerformance;

internal static class GetCouponPerformanceEndpoint
{
    internal static IEndpointRouteBuilder MapGetCouponPerformanceEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/admin/coupons/{id:guid}/performance", HandleAsync).RequireAuthorization("AdminOnly");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(Guid id, IPromotionsDbContext db,
        CancellationToken cancellationToken)
    {
        var coupon = await db.Query<Coupon>().FirstOrDefaultAsync(item => item.Id == new CouponId(id), cancellationToken)
            ?? throw DomainException.NotFound(ErrorCodes.CouponInvalid, "کد تخفیف پیدا نشد.");

        var redemptions = await db.Query<CouponRedemption>()
            .Where(item => item.CouponId == coupon.Id)
            .GroupBy(item => item.Status)
            .Select(group => new { Status = group.Key, Count = group.Count(), Amount = group.Sum(item => item.Amount) })
            .ToListAsync(cancellationToken);

        int CountOf(RedemptionStatus status) => redemptions.FirstOrDefault(row => row.Status == status)?.Count ?? 0;
        var discountGiven = redemptions
            .Where(row => row.Status == RedemptionStatus.Consumed)
            .Sum(row => row.Amount);

        return Results.Ok(new CouponPerformanceResponse(
            coupon.Id.Value,
            coupon.Code,
            CountOf(RedemptionStatus.Reserved),
            CountOf(RedemptionStatus.Consumed),
            CountOf(RedemptionStatus.Released),
            discountGiven,
            coupon.GlobalLimit,
            coupon.PerUserLimit,
            coupon.UsedCount));
    }
}
