namespace OnlineShop.Shared.Contracts;

/// <summary>
/// The only way another module touches coupons. Cart asks whether a code is usable and what it
/// is worth; Orders reserves it at creation, consumes it on payment success and releases it on
/// cancel or failure (D-10). The implementation lives in the Promotions module.
/// </summary>
public interface ICouponService
{
    /// <summary>
    /// Checks a code against the cart subtotal and returns the discount it would give.
    /// A rejection carries a stable <see cref="ErrorCodes"/> value so the storefront can explain it.
    /// </summary>
    Task<CouponValidation> ValidateAsync(string code, decimal subtotal, Guid? customerId,
        CancellationToken cancellationToken = default);

    /// <summary>Records a redemption in the <c>Reserved</c> state. Does not count usage yet (D-10).</summary>
    Task ReserveAsync(Guid couponId, Guid orderId, Guid? customerId, decimal amount,
        CancellationToken cancellationToken = default);

    /// <summary>Counts the use with a conditional update, so a global limit can never be exceeded.</summary>
    Task<bool> ConsumeAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Marks the redemption released; the usage count was never incremented.</summary>
    Task ReleaseAsync(Guid orderId, string reason, CancellationToken cancellationToken = default);
}

/// <summary>
/// The result of checking a coupon. <see cref="Discount"/> is already clamped to the subtotal,
/// so it can be handed straight to the pricing engine as an order-level discount.
/// </summary>
public sealed record CouponValidation(
    bool IsValid,
    Guid? CouponId,
    string? Code,
    decimal Discount,
    string? Reason = null,
    string? ErrorCode = null)
{
    public static CouponValidation Invalid(string errorCode, string reason) =>
        new(false, null, null, 0, reason, errorCode);
}
