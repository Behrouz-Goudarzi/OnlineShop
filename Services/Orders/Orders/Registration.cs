using FluentValidation;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.Orders.Features;
using OnlineShop.Services.Orders.Features.Orders;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Orders;

public static class Registration
{
    public static IServiceCollection AddOrdersPersistence(this IServiceCollection services,
        Action<DbContextOptionsBuilder> configureOptions)
    {
        services.AddDbContext<OrdersDbContext>(configureOptions);
        services.AddScoped<IOrdersDbContext>(provider => provider.GetRequiredService<OrdersDbContext>());
        return services;
    }

    public static IServiceCollection AddOrdersFeatures(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(Registration).Assembly, includeInternalTypes: true);
        services.AddScoped<IOrderPaymentSettler, OrderPaymentSettler>();
        services.AddScoped<IOrderPaymentReader, OrderPaymentReader>();
        services.AddScoped<IOrderReturnReader, OrderReturnReader>();
        services.AddHostedService<OrderExpiryWorker>();
        return services;
    }

    public static IEndpointRouteBuilder MapOrdersCommands(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapOrderCommandEndpoints();

    public static IEndpointRouteBuilder MapOrdersQueries(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapOrderQueryEndpoints();

    public static IEndpointRouteBuilder MapOrdersEndpoints(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapOrdersCommands().MapOrdersQueries();
}
