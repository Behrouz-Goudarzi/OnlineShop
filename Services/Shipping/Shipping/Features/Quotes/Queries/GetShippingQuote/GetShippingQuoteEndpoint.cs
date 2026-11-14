using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Shipping.Features.Quotes.Queries.GetShippingQuote;

internal static class GetShippingQuoteEndpoint
{
    internal static IEndpointRouteBuilder MapGetShippingQuoteEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/shipping/quote", GetShippingQuoteHandler.HandleAsync)
            .AllowAnonymous()
            .AddEndpointFilter<ValidationEndpointFilter<ShippingQuoteRequest>>();
        return endpoints;
    }
}
