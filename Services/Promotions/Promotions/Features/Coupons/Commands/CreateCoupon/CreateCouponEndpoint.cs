using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Promotions.Domain.Coupons;
using OnlineShop.Services.Promotions.Persistence;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Promotions.Features.Coupons.Commands.CreateCoupon;

internal static class CreateCouponEndpoint
{
    internal static IEndpointRouteBuilder MapCreateCouponEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/admin/coupons", HandleAsync).RequireAuthorization("AdminOnly");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(CreateCouponRequest request, IPromotionsDbContext db,
        CancellationToken cancellationToken)
    {
        var code = (request.Code ?? string.Empty).Trim().ToUpperInvariant();
        if (await db.Query<Coupon>().AnyAsync(coupon => coupon.Code == code, cancellationToken))
            throw DomainException.Conflict(ErrorCodes.CouponInvalid, "این کد تخفیف قبلاً ثبت شده است.");

        var coupon = Coupon.Create(code, request.Kind, request.Value, request.MinimumSubtotal,
            request.StartsAt ?? DateTimeOffset.UtcNow, request.EndsAt, request.GlobalLimit,
            request.PerUserLimit, request.IsExclusive);
        db.Set<Coupon>().Add(coupon);
        await db.SaveChangesAsync(cancellationToken);

        return Results.Created($"/api/admin/coupons/{coupon.Id.Value}",
            new { id = coupon.Id.Value, code = coupon.Code, status = coupon.Status.ToString() });
    }
}
