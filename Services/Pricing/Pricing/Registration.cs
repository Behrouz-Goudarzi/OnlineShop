using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.Pricing.Domain;
using OnlineShop.Services.Pricing.Features.Pricing.Queries.QuoteCart;

namespace OnlineShop.Services.Pricing;

public static class Registration
{
    /// <summary>
    /// Pricing is a pure domain module: it owns no database, only the rules and the quote endpoint.
    /// </summary>
    public static IServiceCollection AddPricingFeatures(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<PricingOptions>(configuration.GetSection(PricingOptions.SectionName));
        return services;
    }

    public static IEndpointRouteBuilder MapPricingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapQuoteCartEndpoint();
        return endpoints;
    }
}
