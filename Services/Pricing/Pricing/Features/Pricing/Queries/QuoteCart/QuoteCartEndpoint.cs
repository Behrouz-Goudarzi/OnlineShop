using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using OnlineShop.Services.Pricing.Domain;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Errors;
using OnlineShop.Shared.Seedwork.ValueObjects;

namespace OnlineShop.Services.Pricing.Features.Pricing.Queries.QuoteCart;

internal static class QuoteCartEndpoint
{
    internal static IEndpointRouteBuilder MapQuoteCartEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/cart/quote", HandleAsync)
            .AllowAnonymous()
            .RequireRateLimiting("public-write");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(
        QuoteCartRequest request,
        IProductSnapshotReader products,
        IShippingQuoteReader shippingQuotes,
        IOptions<PricingOptions> options,
        Currency currency,
        CancellationToken cancellationToken)
    {
        if (request.Items is null || request.Items.Count == 0)
            throw DomainException.Invalid(ErrorCodes.RequestInvalid, "برای محاسبهٔ قیمت، حداقل یک کالا لازم است.");

        var productIds = request.Items.Select(item => item.ProductId).Distinct().ToArray();
        var snapshots = await products.GetManyAsync(productIds, cancellationToken);
        var byId = snapshots.ToDictionary(snapshot => snapshot.ProductId);

        var lines = new List<PricingLineInput>(request.Items.Count);
        foreach (var item in request.Items)
        {
            if (!byId.TryGetValue(item.ProductId, out var product))
                throw DomainException.Invalid(ErrorCodes.CartProductUnavailable,
                    "یکی از کالاهای سبد خرید پیدا نشد یا برای فروش در دسترس نیست.");

            lines.Add(new PricingLineInput(
                product.ProductId,
                product.Name,
                product.UnitPrice,
                item.Quantity,
                product.ByWeight,
                product.MinimumQuantity,
                product.Increment,
                product.MaximumQuantity,
                product.DiscountTiers,
                null,
                item.ExpectedUnitPrice));
        }

        // Shipping is priced from the discounted subtotal, so the first pass finds that number
        // and the second pass produces the final breakdown with the real fee.
        var preliminary = PricingCalculator.Quote(lines, options.Value, currency.Code);
        var shippingFee = 0m;
        if (request.ShippingZoneId is { } zoneId && request.ShippingMethodId is { } methodId)
        {
            var fee = await shippingQuotes.GetFeeAsync(
                preliminary.Subtotal - preliminary.Discount, zoneId, methodId, request.DeliverySlotId, cancellationToken);
            if (!fee.HasValue)
                throw DomainException.Invalid(ErrorCodes.ShippingZoneIncomplete,
                    "روش ارسال یا منطقهٔ انتخاب‌شده فعال یا معتبر نیست.");
            shippingFee = fee.Value;
        }

        var quote = PricingCalculator.Quote(lines, options.Value, currency.Code, shippingFee);
        return Results.Ok(Map(quote));
    }

    private static QuoteCartResponse Map(CartQuoteResult quote) => new(
        quote.Lines.Select(line => new QuoteLineResponse(
            line.ProductId.ToString(),
            line.Name,
            line.UnitPrice,
            line.Quantity,
            line.ByWeight,
            line.Gross,
            line.TotalDiscount,
            line.Net,
            line.Tax,
            line.TaxRate,
            line.PriceChanged)).ToArray(),
        quote.Subtotal,
        quote.Discount,
        quote.Shipping,
        quote.Tax,
        quote.Total,
        quote.Currency,
        quote.PricesIncludeTax,
        quote.Warnings);
}
