using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Promotions.Domain.Coupons;
using OnlineShop.Services.Promotions.Domain.Coupons.Enumerations;
using OnlineShop.Services.Promotions.Domain.Coupons.StronglyTypeds;
using OnlineShop.Services.Promotions.Persistence;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Promotions.Features.Coupons.Commands.ChangeCouponStatus;

internal static class ChangeCouponStatusEndpoint
{
    internal static IEndpointRouteBuilder MapChangeCouponStatusEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/admin/coupons/{id:guid}/status", HandleAsync).RequireAuthorization("AdminOnly");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(Guid id, ChangeCouponStatusRequest request,
        IPromotionsDbContext db, CancellationToken cancellationToken)
    {
        var coupon = await db.Set<Coupon>().FirstOrDefaultAsync(item => item.Id == new CouponId(id), cancellationToken)
            ?? throw DomainException.NotFound(ErrorCodes.CouponInvalid, "کد تخفیف پیدا نشد.");

        switch (request.Status)
        {
            case CouponStatus.Active: coupon.Activate(); break;
            case CouponStatus.Disabled: coupon.Disable(); break;
            case CouponStatus.Archived: coupon.Archive(); break;
            default:
                throw DomainException.Invalid(ErrorCodes.CouponInvalid, "وضعیت درخواستی برای کد تخفیف مجاز نیست.");
        }

        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new { id = coupon.Id.Value, status = coupon.Status.ToString() });
    }
}
