using OnlineShop.Services.Promotions.Domain.Coupons.Enumerations;

namespace OnlineShop.Services.Promotions.Features.Coupons;

internal sealed record CouponListItem(
    Guid Id,
    string Code,
    string Kind,
    decimal Value,
    decimal MinimumSubtotal,
    DateTimeOffset StartsAt,
    DateTimeOffset? EndsAt,
    int GlobalLimit,
    int PerUserLimit,
    int UsedCount,
    bool IsExclusive,
    string Status,
    string ETag);

internal sealed record CouponPage(IReadOnlyList<CouponListItem> Items, int Page, int PageSize, int TotalCount);

internal sealed record CreateCouponRequest(
    string Code,
    CouponKind Kind,
    decimal Value,
    decimal MinimumSubtotal = 0,
    DateTimeOffset? StartsAt = null,
    DateTimeOffset? EndsAt = null,
    int GlobalLimit = 0,
    int PerUserLimit = 0,
    bool IsExclusive = false);

internal sealed record UpdateCouponRequest(
    CouponKind Kind,
    decimal Value,
    decimal MinimumSubtotal,
    DateTimeOffset StartsAt,
    DateTimeOffset? EndsAt,
    int GlobalLimit,
    int PerUserLimit,
    bool IsExclusive);

internal sealed record ChangeCouponStatusRequest(CouponStatus Status);

internal sealed record CouponPerformanceResponse(
    Guid Id,
    string Code,
    int Reserved,
    int Consumed,
    int Released,
    decimal DiscountGiven,
    int GlobalLimit,
    int PerUserLimit,
    int UsedCount);
