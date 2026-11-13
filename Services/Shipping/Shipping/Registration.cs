using FluentValidation;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.Shipping.Features;
using OnlineShop.Services.Shipping.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Shipping;

public static class Registration
{
    public static IServiceCollection AddShippingPersistence(this IServiceCollection services, Action<DbContextOptionsBuilder> configure) { services.AddDbContext<ShippingDbContext>(configure); services.AddScoped<IShippingDbContext>(p => p.GetRequiredService<ShippingDbContext>()); return services; }
    public static IServiceCollection AddShippingFeatures(this IServiceCollection services) { services.AddValidatorsFromAssembly(typeof(Registration).Assembly, includeInternalTypes: true); services.AddScoped<IShippingQuoteReader, ShippingQuoteReader>(); return services; }
    public static IEndpointRouteBuilder MapShippingEndpoints(this IEndpointRouteBuilder endpoints) => endpoints.MapShippingApiEndpoints();
}
