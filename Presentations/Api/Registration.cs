using OnlineShop.Services.Catalog;
using OnlineShop.Services.Inventory;
using OnlineShop.Services.Accounting;
using OnlineShop.Services.Orders;
using OnlineShop.Services.Payments;
using OnlineShop.Services.Cart;
using OnlineShop.Services.Identity;
using OnlineShop.Services.Identity.Features.Auth;
using OnlineShop.Services.Engagement;
using OnlineShop.Services.Content;
using OnlineShop.Services.Advertising;
using OnlineShop.Services.Shipping;
using OnlineShop.Services.SiteSettings;
using OnlineShop.Services.Audit;
using OnlineShop.Services.Promotions;
using OnlineShop.Services.Returns;
using OnlineShop.Services.Loyalty;
using OnlineShop.Shared.Seedwork.Pricing;
using OnlineShop.Api.Infrastructure.Exceptions;
using OnlineShop.Api.Infrastructure.Security;
using OnlineShop.Api.Infrastructure.Notifications;
using OnlineShop.Api.Features.Uploads;
using OnlineShop.Api.Features.Privacy;
using OnlineShop.Shared.Seedwork.Database;
using OnlineShop.Shared.Seedwork;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace OnlineShop.Api;

public static class Registration
{
    public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
        services.AddSingleton<OnlineShop.Shared.Contracts.INotificationSink, LoggingNotificationSink>();
        services.Configure<CurrencyOptions>(configuration.GetSection(CurrencyOptions.SectionName));
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<CurrencyOptions>>().Value.DisplayCurrency);
        var connectionString = configuration.GetConnectionString("Catalog")
            ?? throw new InvalidOperationException("ConnectionStrings:Catalog تنظیم نشده است.");

        services.AddCatalogPersistence(options => options.UseSqlServer(connectionString));
        var inventoryConnectionString = configuration.GetConnectionString("Inventory")
            ?? throw new InvalidOperationException("ConnectionStrings:Inventory تنظیم نشده است.");
        services.AddInventoryPersistence(options => options.UseSqlServer(inventoryConnectionString));
        services.AddInventoryOptions(configuration);
        var accountingConnectionString = configuration.GetConnectionString("Accounting")
            ?? throw new InvalidOperationException("ConnectionStrings:Accounting تنظیم نشده است.");
        services.AddAccountingPersistence(options => options.UseSqlServer(accountingConnectionString));
        services.AddAccountingFeatures(configuration);
        var ordersConnectionString = configuration.GetConnectionString("Orders")
            ?? throw new InvalidOperationException("ConnectionStrings:Orders تنظیم نشده است.");
        services.AddOrdersPersistence(options => options.UseSqlServer(ordersConnectionString));
        services.AddOrdersFeatures(configuration);
        var paymentsConnectionString = configuration.GetConnectionString("Payments")
            ?? throw new InvalidOperationException("ConnectionStrings:Payments تنظیم نشده است.");
        services.AddPaymentsPersistence(options => options.UseSqlServer(paymentsConnectionString));
        services.AddPaymentsFeatures(configuration);
        var cartConnectionString = configuration.GetConnectionString("Cart")
            ?? throw new InvalidOperationException("ConnectionStrings:Cart تنظیم نشده است.");
        services.AddCartPersistence(options => options.UseSqlServer(cartConnectionString));
        services.AddIdentityService(configuration, environment);
        var engagementConnectionString = configuration.GetConnectionString("Engagement")
            ?? throw new InvalidOperationException("ConnectionStrings:Engagement تنظیم نشده است.");
        services.AddEngagementPersistence(options => options.UseSqlServer(engagementConnectionString));
        var contentConnectionString = configuration.GetConnectionString("Content")
            ?? throw new InvalidOperationException("ConnectionStrings:Content تنظیم نشده است.");
        services.AddContentPersistence(options => options.UseSqlServer(contentConnectionString));
        services.AddContentFeatures();
        var advertisingConnectionString = configuration.GetConnectionString("Advertising")
            ?? throw new InvalidOperationException("ConnectionStrings:Advertising تنظیم نشده است.");
        services.AddAdvertisingPersistence(options => options.UseSqlServer(advertisingConnectionString));
        services.AddAdvertisingFeatures();
        var shippingConnectionString = configuration.GetConnectionString("Shipping")
            ?? throw new InvalidOperationException("ConnectionStrings:Shipping تنظیم نشده است.");
        services.AddShippingPersistence(options => options.UseSqlServer(shippingConnectionString));
        services.AddShippingFeatures();
        var siteSettingsConnectionString = configuration.GetConnectionString("SiteSettings")
            ?? throw new InvalidOperationException("ConnectionStrings:SiteSettings تنظیم نشده است.");
        services.AddSiteSettingsPersistence(options => options.UseSqlServer(siteSettingsConnectionString));
        services.AddSiteSettingsFeatures();
        // The audit trail has its own context. A dedicated "Audit" database can be configured
        // later; until then it lives beside the settings data so no new secret is required.
        var auditConnectionString = configuration.GetConnectionString("Audit")
            ?? siteSettingsConnectionString;
        services.AddAuditPersistence(options => options.UseSqlServer(auditConnectionString));
        // Coupons default to the catalog database so no new secret is required; a dedicated
        // "Promotions" connection string takes over as soon as one is configured.
        var promotionsConnectionString = configuration.GetConnectionString("Promotions") ?? connectionString;
        services.AddPromotionsPersistence(options => options.UseSqlServer(promotionsConnectionString));
        // Returns default to the orders database so no new secret is required; a dedicated
        // "Returns" connection string takes over as soon as one is configured.
        var returnsConnectionString = configuration.GetConnectionString("Returns")
            ?? configuration.GetConnectionString("Orders") ?? connectionString;
        services.AddReturnsPersistence(options => options.UseSqlServer(returnsConnectionString));
        // Wallet, gift cards, the club, referrals and abandoned carts. They default to the orders
        // database so no new secret is required; a dedicated "Loyalty" connection string takes over
        // as soon as one is configured.
        var loyaltyConnectionString = configuration.GetConnectionString("Loyalty")
            ?? configuration.GetConnectionString("Orders") ?? connectionString;
        services.AddLoyaltyPersistence(options => options.UseSqlServer(loyaltyConnectionString));
        services.AddLoyaltyFeatures(configuration);
        // Pricing is a shared kernel: the rules live in Shared/Shared/Seedwork/Pricing so every
        // module can price a cart or an order without a cross-module project reference.
        services.Configure<PricingOptions>(configuration.GetSection(PricingOptions.SectionName));
        services.AddCatalogFeatures();
        services.AddProblemDetails();
        services.AddExceptionHandler<ApiExceptionHandler>();
        services.AddApiRateLimiting(configuration);
        var configuredOrigins = configuration.GetSection("Cors:Origins").Get<string[]>();
        var origins = (configuredOrigins is { Length: > 0 }
                ? configuredOrigins
                : new[] { "http://localhost:50001", "https://localhost:7049", "http://localhost:5091", "https://localhost:7081" })
            .Where(origin => !string.IsNullOrWhiteSpace(origin))
            .Select(origin => origin.Trim().TrimEnd('/'))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        services.AddCors(options => options.AddPolicy("WebApp", policy => policy
            .WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .SetPreflightMaxAge(TimeSpan.FromHours(1))));
        return services;
    }

    public static IEndpointRouteBuilder MapApiEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapCatalogCommands();
        endpoints.MapCatalogQueries();
        endpoints.MapInventoryEndpoints();
        endpoints.MapAccountingEndpoints();
        endpoints.MapOrdersEndpoints();
        endpoints.MapPaymentsEndpoints();
        endpoints.MapCartServiceEndpoints();
        endpoints.MapIdentityEndpoints();
        endpoints.MapEngagementEndpoints();
        endpoints.MapContentEndpoints();
        endpoints.MapAdvertisingEndpoints();
        endpoints.MapShippingEndpoints();
        endpoints.MapSiteSettingsEndpoints();
        endpoints.MapAuditEndpoints();
        endpoints.MapPromotionsEndpoints();
        endpoints.MapReturnsEndpoints();
        endpoints.MapLoyaltyEndpoints();
        endpoints.MapUploadImageEndpoint();
        endpoints.MapUploadMediaEndpoint();
        endpoints.MapPrivacyEndpoints();
        return endpoints;
    }
}
