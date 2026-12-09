using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OnlineShop.Services.Orders.Features;
using OnlineShop.Services.Orders.Features.Orders;
using OnlineShop.Services.Orders.Features.Orders.Commands.CancelOrderLines;
using OnlineShop.Services.Orders.Features.Orders.Queries.GetCancellationReceipt;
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

    public static IServiceCollection AddOrdersFeatures(this IServiceCollection services,
        Microsoft.Extensions.Configuration.IConfiguration? configuration = null)
    {
        services.TryAddSingleton<OnlineShop.Shared.IClock, OnlineShop.Shared.SystemClock>();
        services.AddValidatorsFromAssembly(typeof(Registration).Assembly, includeInternalTypes: true);
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, CancellationReceiptAuthorizationResultHandler>();
        // §6: the fulfilment SLA is a knob, not a constant.
        services.Configure<OrdersOptions>(options =>
        {
            var section = configuration?.GetSection(OrdersOptions.SectionName);
            if (section is null) return;
            if (int.TryParse(section[nameof(OrdersOptions.FulfilmentSlaHours)], out var slaHours))
                options.FulfilmentSlaHours = slaHours;
            if (int.TryParse(section[nameof(OrdersOptions.SlaQueuePageSize)], out var pageSize))
                options.SlaQueuePageSize = pageSize;
            if (bool.TryParse(section[nameof(OrdersOptions.EnableIdempotentPartialCancellationEndpoint)],
                    out var enableIdempotentCancellation))
                options.EnableIdempotentPartialCancellationEndpoint = enableIdempotentCancellation;
            if (bool.TryParse(section[nameof(OrdersOptions.EnableCancellationReceiptQueryEndpoint)],
                    out var enableCancellationReceiptQuery))
                options.EnableCancellationReceiptQueryEndpoint = enableCancellationReceiptQuery;
            section.GetSection(nameof(OrdersOptions.CancellationRestockWorker))
                .Bind(options.CancellationRestockWorker);
        });
        services.AddScoped<CancelOrderLinesCommandHandler>();
        services.AddScoped<DeliverOrderCancellationRestockHandler>();
        services.AddScoped<IOrderPaymentSettler, OrderPaymentSettler>();
        services.AddScoped<IOrderPaymentReader, OrderPaymentReader>();
        services.AddScoped<IOrderReturnReader, OrderReturnReader>();
        services.AddHostedService<OrderExpiryWorker>();
        services.AddHostedService<OrderCancellationRestockWorker>();
        // §10: the report window and row cap are owner-changeable, not compiled in.
        services.Configure<ReportOptions>(options =>
        {
            var section = configuration?.GetSection(ReportOptions.SectionName);
            if (section is null) return;
            if (int.TryParse(section[nameof(ReportOptions.DefaultWindowDays)], out var days)) options.DefaultWindowDays = days;
            if (int.TryParse(section[nameof(ReportOptions.MaxWindowDays)], out var max)) options.MaxWindowDays = max;
            if (int.TryParse(section[nameof(ReportOptions.MaxOrdersScanned)], out var cap)) options.MaxOrdersScanned = cap;
            if (int.TryParse(section[nameof(ReportOptions.TopProductsDefault)], out var top)) options.TopProductsDefault = top;
        });
        return services;
    }

    public static IEndpointRouteBuilder MapOrdersCommands(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapOrderCommandEndpoints();

    public static IEndpointRouteBuilder MapOrdersQueries(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapOrderQueryEndpoints();

    public static IEndpointRouteBuilder MapOrdersEndpoints(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapOrdersCommands().MapOrdersQueries();
}
