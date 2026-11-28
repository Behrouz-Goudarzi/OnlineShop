using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using OnlineShop.Services.Cart.Features.Cart.Queries.QuoteCart;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Errors;
using OnlineShop.Shared.Seedwork.Pricing;
using OnlineShop.Shared.Seedwork.ValueObjects;
using System.Security.Claims;

namespace OnlineShop.Services.Cart.Features.Cart.Commands.ApplyCoupon;

/// <summary>
/// D-03/D-10: one coupon per order. The code is validated against the discounted subtotal and the
/// resulting amount is handed to the pricing engine as an order-level discount, so the coupon
/// can never push a line or the total below zero.
/// </summary>
internal static class ApplyCouponEndpoint
{
    internal static IEndpointRouteBuilder MapApplyCouponEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/cart/coupon", HandleApplyAsync)
            .AllowAnonymous()
            .RequireRateLimiting("public-write");
        // Removing a coupon is stateless: the client simply re-quotes without a code.
        endpoints.MapDelete("/api/cart/coupon", () => Results.NoContent()).AllowAnonymous();
        return endpoints;
    }

    private static async Task<IResult> HandleApplyAsync(
        ApplyCouponRequest request,
        HttpContext httpContext,
        IProductSnapshotReader products,
        IShippingQuoteReader shippingQuotes,
        ICouponService coupons,
        IOptions<PricingOptions> options,
        Currency currency,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Code))
            throw DomainException.Invalid(ErrorCodes.CouponInvalid, "کد تخفیف را وارد کنید.");

        var (lines, _) = await CartQuoteBuilder.BuildLinesAsync(request.Items, products, cancellationToken);
        var pricing = options.Value;

        // The coupon is checked against the subtotal after automatic promotions, which is the
        // amount the customer would pay without a coupon (D-02).
        var baseline = PricingCalculator.Quote(lines, pricing, currency.Code);
        var payableSubtotal = baseline.Subtotal - baseline.Discount;

        var customerId = Guid.TryParse(httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier), out var parsed)
            ? parsed
            : (Guid?)null;

        var validation = await coupons.ValidateAsync(request.Code, payableSubtotal, customerId, cancellationToken);
        if (!validation.IsValid)
            return Results.Problem(
                title: "کد تخفیف اعمال نشد",
                detail: validation.Reason,
                statusCode: StatusCodes.Status422UnprocessableEntity,
                extensions: new Dictionary<string, object?> { ["code"] = validation.ErrorCode });

        var quote = await CartQuoteBuilder.QuoteAsync(lines, pricing, currency.Code, shippingQuotes,
            request.ShippingZoneId, request.ShippingMethodId, request.DeliverySlotId,
            validation.Discount, cancellationToken);

        return Results.Ok(new ApplyCouponResponse(
            QuoteCartEndpoint.Map(quote),
            new AppliedCouponResponse(validation.Code!, validation.Discount, validation.CouponId!.Value)));
    }
}

internal sealed record ApplyCouponRequest(
    string Code,
    IReadOnlyList<QuoteCartItem> Items,
    Guid? ShippingZoneId = null,
    Guid? ShippingMethodId = null,
    Guid? DeliverySlotId = null);

internal sealed record ApplyCouponResponse(QuoteCartResponse Quote, AppliedCouponResponse Coupon);

internal sealed record AppliedCouponResponse(string Code, decimal Discount, Guid CouponId);
