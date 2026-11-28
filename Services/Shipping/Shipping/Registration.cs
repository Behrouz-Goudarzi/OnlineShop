using FluentValidation;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.Shipping.Features;
using OnlineShop.Services.Shipping.Features.DeliverySlots.Capacity;
using OnlineShop.Services.Shipping.Features.Options;
using OnlineShop.Services.Shipping.Features.Quotes;
using OnlineShop.Services.Shipping.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Shipping;

public static class Registration
{
    public static IServiceCollection AddShippingPersistence(this IServiceCollection services,
        Action<DbContextOptionsBuilder> configure)
    {
        services.AddDbContext<ShippingDbContext>(configure);
        services.AddScoped<IShippingDbContext>(provider => provider.GetRequiredService<ShippingDbContext>());
        return services;
    }

    public static IServiceCollection AddShippingFeatures(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(Registration).Assembly, includeInternalTypes: true);
        services.AddScoped<IShippingQuoteReader, ShippingQuoteReader>();
        services.AddScoped<IShippingSlotReserver, SlotCapacityService>();
        services.AddScoped<IShippingOptionsReader, ShippingOptionsReader>();
        return services;
    }

    public static IEndpointRouteBuilder MapShippingCommands(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapShippingCommandEndpoints();

    public static IEndpointRouteBuilder MapShippingQueries(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapShippingQueryEndpoints();

    public static IEndpointRouteBuilder MapShippingEndpoints(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapShippingCommands().MapShippingQueries();
}
