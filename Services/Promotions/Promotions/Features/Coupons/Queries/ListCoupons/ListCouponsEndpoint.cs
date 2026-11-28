using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Promotions.Domain.Coupons;
using OnlineShop.Services.Promotions.Persistence;

namespace OnlineShop.Services.Promotions.Features.Coupons.Queries.ListCoupons;

internal static class ListCouponsEndpoint
{
    internal static IEndpointRouteBuilder MapListCouponsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/admin/coupons", HandleAsync).RequireAuthorization("AdminOnly");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(IPromotionsDbContext db, int page = 1, int pageSize = 20,
        string? search = null, string? status = null, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.Query<Coupon>();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToUpperInvariant();
            query = query.Where(coupon => coupon.Code.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<Domain.Coupons.Enumerations.CouponStatus>(status, true, out var parsed))
            query = query.Where(coupon => coupon.Status == parsed);

        var total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderByDescending(coupon => coupon.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);

        var items = rows.Select(coupon => new CouponListItem(
            coupon.Id.Value,
            coupon.Code,
            coupon.Kind.ToString(),
            coupon.Value,
            coupon.MinimumSubtotal,
            coupon.StartsAt,
            coupon.EndsAt,
            coupon.GlobalLimit,
            coupon.PerUserLimit,
            coupon.UsedCount,
            coupon.IsExclusive,
            coupon.Status.ToString(),
            Convert.ToBase64String(coupon.RowVersion))).ToArray();

        return Results.Ok(new CouponPage(items, page, pageSize, total));
    }
}
