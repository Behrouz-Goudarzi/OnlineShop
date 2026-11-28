using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Promotions.Domain.Coupons;
using OnlineShop.Services.Promotions.Domain.Coupons.StronglyTypeds;
using OnlineShop.Services.Promotions.Persistence;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Promotions.Features.Coupons.Commands.UpdateCoupon;

internal static class UpdateCouponEndpoint
{
    internal static IEndpointRouteBuilder MapUpdateCouponEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("/api/admin/coupons/{id:guid}", HandleAsync).RequireAuthorization("AdminOnly");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(Guid id, UpdateCouponRequest request, HttpRequest httpRequest,
        IPromotionsDbContext db, CancellationToken cancellationToken)
    {
        var coupon = await db.Set<Coupon>().FirstOrDefaultAsync(item => item.Id == new CouponId(id), cancellationToken)
            ?? throw DomainException.NotFound(ErrorCodes.CouponInvalid, "کد تخفیف پیدا نشد.");

        // D-14: an admin who edited a stale copy must reload instead of overwriting another change.
        var ifMatch = httpRequest.Headers["If-Match"].FirstOrDefault()?.Trim('"');
        if (!string.IsNullOrWhiteSpace(ifMatch) && ifMatch != "*"
            && ifMatch != Convert.ToBase64String(coupon.RowVersion))
            throw DomainException.Conflict(ErrorCodes.ConcurrencyConflict,
                "این کد تخفیف توسط کاربر دیگری تغییر کرده است؛ صفحه را تازه کنید.");

        coupon.Update(request.Kind, request.Value, request.MinimumSubtotal, request.StartsAt, request.EndsAt,
            request.GlobalLimit, request.PerUserLimit, request.IsExclusive);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw DomainException.Conflict(ErrorCodes.ConcurrencyConflict,
                "این کد تخفیف توسط کاربر دیگری تغییر کرده است؛ صفحه را تازه کنید.");
        }

        return Results.Ok(new { id = coupon.Id.Value, etag = Convert.ToBase64String(coupon.RowVersion) });
    }
}
