using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using OnlineShop.Shared.Seedwork.Pricing;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Errors;
using OnlineShop.Shared.Seedwork.ValueObjects;

namespace OnlineShop.Services.Cart.Features.Cart.Queries.QuoteCart;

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
        var (lines, _) = await CartQuoteBuilder.BuildLinesAsync(request.Items, products, cancellationToken);
        var quote = await CartQuoteBuilder.QuoteAsync(lines, options.Value, currency.Code, shippingQuotes,
            request.ShippingZoneId, request.ShippingMethodId, request.DeliverySlotId, 0, cancellationToken);
        return Results.Ok(Map(quote));
    }

    internal static QuoteCartResponse Map(CartQuoteResult quote) => new(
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
