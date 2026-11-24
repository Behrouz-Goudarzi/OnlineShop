using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Storefront;
using OnlineShop.Storefront.Application.Interfaces;
using OnlineShop.Storefront.Application.State;
using OnlineShop.Storefront.Infrastructure.Api;
using WebApp.Infrastructure.Auth;
using WebApp.Infrastructure.Demo;
using WebApp.Infrastructure;

namespace WebApp;

public static class Registration
{
    public static IServiceCollection AddWebApp(this IServiceCollection services, IConfiguration configuration)
    {
        var options = new WebAppOptions(configuration.GetValue<bool>("BackendApi:UseDemoApi"));
        services.AddSingleton(options);
        services.AddSingleton<ITokenStorage, LocalStorageTokenStorage>();
        services.AddAuthorizationCore();
        services.AddScoped<AuthenticationStateProvider, SessionAuthenticationStateProvider>();
        services.AddHttpClient<ContentPageApiClient>(client => client.BaseAddress = new Uri(configuration["BackendApi:BaseUrl"] ?? "https://localhost:7126/"));
        services.AddHttpClient<SiteSettingsApiClient>(client => client.BaseAddress = new Uri(configuration["BackendApi:BaseUrl"] ?? "https://localhost:7126/"));
        return options.UseDemoApi
            ? services.AddStorefront(configuration, AddDemoClients)
            : services.AddStorefront(configuration);
    }

    private static void AddDemoClients(IServiceCollection services)
    {
        services.AddScoped<AuthApiClient>();
        services.AddScoped<DemoStoreApiClient>();
        services.AddScoped<IProductApiClient>(s => s.GetRequiredService<DemoStoreApiClient>());
        services.AddScoped<ICategoryApiClient>(s => s.GetRequiredService<DemoStoreApiClient>());
        services.AddScoped<ICartApiClient>(s => s.GetRequiredService<DemoStoreApiClient>());
        services.AddScoped<IPromotionApiClient>(s => s.GetRequiredService<DemoStoreApiClient>());
        services.AddScoped<IAdvertisingApiClient>(s => s.GetRequiredService<DemoStoreApiClient>());
        services.AddScoped<IAddressApiClient>(s => s.GetRequiredService<DemoStoreApiClient>());
        services.AddScoped<IDeliveryApiClient>(s => s.GetRequiredService<DemoStoreApiClient>());
        services.AddScoped<IShippingApiClient>(s => s.GetRequiredService<DemoStoreApiClient>());
        services.AddScoped<IOrderApiClient>(s => s.GetRequiredService<DemoStoreApiClient>());
        services.AddScoped<IAccountApiClient>(s => s.GetRequiredService<DemoStoreApiClient>());
        services.AddScoped<IWishlistApiClient>(s => s.GetRequiredService<DemoStoreApiClient>());
        services.AddScoped<IProductCommentApiClient>(s => s.GetRequiredService<DemoStoreApiClient>());
    }
}
