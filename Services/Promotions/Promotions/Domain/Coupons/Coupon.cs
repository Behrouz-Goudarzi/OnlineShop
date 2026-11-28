using OnlineShop.Services.Promotions.Domain.Coupons.Enumerations;
using OnlineShop.Services.Promotions.Domain.Coupons.StronglyTypeds;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Promotions.Domain.Coupons;

/// <summary>
/// A discount code. The aggregate owns the rules that decide whether a code may be used at all;
/// the race-safe usage counter is incremented in the database with a conditional update so two
/// buyers cannot both take the last use (D-10).
/// </summary>
public sealed class Coupon : AggregateRoot<CouponId>
{
    private Coupon() : base(CouponId.Empty) { Code = string.Empty; }

    private Coupon(CouponId id, string code, CouponKind kind, decimal value, decimal minimumSubtotal,
        DateTimeOffset startsAt, DateTimeOffset? endsAt, int globalLimit, int perUserLimit, bool isExclusive)
        : base(id)
    {
        Code = Normalize(code);
        Kind = kind;
        Value = value;
        MinimumSubtotal = minimumSubtotal;
        StartsAt = startsAt;
        EndsAt = endsAt;
        GlobalLimit = globalLimit;
        PerUserLimit = perUserLimit;
        IsExclusive = isExclusive;
        Status = CouponStatus.Draft;
    }

    public string Code { get; private set; }
    public CouponKind Kind { get; private set; }
    /// <summary>Percent (0–100) for <see cref="CouponKind.Percentage"/>, Rial for <see cref="CouponKind.FixedAmount"/>.</summary>
    public decimal Value { get; private set; }
    public decimal MinimumSubtotal { get; private set; }
    public DateTimeOffset StartsAt { get; private set; }
    public DateTimeOffset? EndsAt { get; private set; }
    /// <summary>0 means unlimited.</summary>
    public int GlobalLimit { get; private set; }
    /// <summary>0 means unlimited.</summary>
    public int PerUserLimit { get; private set; }
    public int UsedCount { get; private set; }
    public bool IsExclusive { get; private set; }
    public CouponStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; private set; } = DateTimeOffset.UtcNow;
    /// <summary>Optimistic concurrency token (D-14); the API maps it to an ETag.</summary>
    public byte[] RowVersion { get; private set; } = [];

    public static Coupon Create(string code, CouponKind kind, decimal value, decimal minimumSubtotal,
        DateTimeOffset startsAt, DateTimeOffset? endsAt = null, int globalLimit = 0, int perUserLimit = 0,
        bool isExclusive = false)
    {
        Validate(code, kind, value, minimumSubtotal, startsAt, endsAt, globalLimit, perUserLimit);
        return new Coupon(CouponId.New(), code, kind, value, minimumSubtotal, startsAt, endsAt,
            globalLimit, perUserLimit, isExclusive);
    }

    public void Update(CouponKind kind, decimal value, decimal minimumSubtotal, DateTimeOffset startsAt,
        DateTimeOffset? endsAt, int globalLimit, int perUserLimit, bool isExclusive)
    {
        if (Status == CouponStatus.Archived)
            throw DomainException.Conflict(ErrorCodes.CouponInvalid, "کد تخفیف بایگانی‌شده قابل ویرایش نیست.");
        Validate(Code, kind, value, minimumSubtotal, startsAt, endsAt, globalLimit, perUserLimit);
        Kind = kind;
        Value = value;
        MinimumSubtotal = minimumSubtotal;
        StartsAt = startsAt;
        EndsAt = endsAt;
        GlobalLimit = globalLimit;
        PerUserLimit = perUserLimit;
        IsExclusive = isExclusive;
        Touch();
    }

    public void Activate()
    {
        if (Status == CouponStatus.Archived)
            throw DomainException.Conflict(ErrorCodes.CouponInvalid, "کد تخفیف بایگانی‌شده قابل فعال‌سازی نیست.");
        Status = CouponStatus.Active;
        Touch();
    }

    public void Disable()
    {
        Status = CouponStatus.Disabled;
        Touch();
    }

    public void Archive()
    {
        Status = CouponStatus.Archived;
        Touch();
    }

    /// <summary>
    /// The full usability check. Returns a stable error code instead of throwing, because the
    /// storefront shows the reason next to the coupon field.
    /// </summary>
    public (bool Ok, string? ErrorCode, string? Reason) CheckUsable(DateTimeOffset now, decimal subtotal, int userRedemptions)
    {
        if (Status != CouponStatus.Active)
            return (false, ErrorCodes.CouponInvalid, "این کد تخفیف فعال نیست.");
        if (now < StartsAt)
            return (false, ErrorCodes.CouponInvalid, "زمان استفاده از این کد هنوز شروع نشده است.");
        if (EndsAt.HasValue && now > EndsAt.Value)
            return (false, ErrorCodes.CouponInvalid, "این کد تخفیف منقضی شده است.");
        if (GlobalLimit > 0 && UsedCount >= GlobalLimit)
            return (false, ErrorCodes.CouponUsageLimit, "سهمیهٔ این کد تخفیف تمام شده است.");
        if (PerUserLimit > 0 && userRedemptions >= PerUserLimit)
            return (false, ErrorCodes.CouponUsageLimit, "سهمیهٔ شما برای این کد تخفیف تمام شده است.");
        if (subtotal < MinimumSubtotal)
            return (false, ErrorCodes.CouponInvalid,
                $"این کد برای سبدهای بالای {MinimumSubtotal:0} ریال است.");
        return (true, null, null);
    }

    public decimal DiscountFor(decimal subtotal) => CouponDiscount.Calculate(Kind, Value, subtotal);

    /// <summary>Used only by the persistence layer after a conditional update succeeds.</summary>
    internal void MarkUsed() => UsedCount++;

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;

    private static string Normalize(string code)
    {
        var cleaned = (code ?? string.Empty).Trim().ToUpperInvariant();
        if (cleaned.Length is < 3 or > 32)
            throw DomainException.Invalid(ErrorCodes.CouponInvalid, "کد تخفیف باید بین ۳ تا ۳۲ نویسه باشد.");
        if (cleaned.Any(character => !char.IsLetterOrDigit(character) && character != '-' && character != '_'))
            throw DomainException.Invalid(ErrorCodes.CouponInvalid,
                "کد تخفیف فقط می‌تواند شامل حرف، رقم، خط تیره و زیرخط باشد.");
        return cleaned;
    }

    private static void Validate(string code, CouponKind kind, decimal value, decimal minimumSubtotal,
        DateTimeOffset startsAt, DateTimeOffset? endsAt, int globalLimit, int perUserLimit)
    {
        Normalize(code);
        if (kind == CouponKind.Percentage && value is <= 0 or > 100)
            throw DomainException.Invalid(ErrorCodes.CouponInvalid, "درصد تخفیف باید بین ۱ تا ۱۰۰ باشد.");
        if (kind == CouponKind.FixedAmount && value <= 0)
            throw DomainException.Invalid(ErrorCodes.CouponInvalid, "مبلغ تخفیف باید بزرگ‌تر از صفر باشد.");
        if (minimumSubtotal < 0)
            throw DomainException.Invalid(ErrorCodes.CouponInvalid, "حداقل مبلغ سبد نمی‌تواند منفی باشد.");
        if (endsAt.HasValue && endsAt.Value <= startsAt)
            throw DomainException.Invalid(ErrorCodes.CouponInvalid, "پایان اعتبار باید بعد از شروع آن باشد.");
        if (globalLimit < 0 || perUserLimit < 0)
            throw DomainException.Invalid(ErrorCodes.CouponInvalid, "سقف استفاده نمی‌تواند منفی باشد.");
    }
}
