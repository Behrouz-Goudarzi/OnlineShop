using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Storefront.Application.Interfaces;
using OnlineShop.Storefront.Application.State;
using OnlineShop.Storefront.Infrastructure.Api;

namespace OnlineShop.Storefront;

public static class Registration
{
    /// <summary>Registers shared state and live API clients, or host-supplied implementations of the API interfaces.</summary>
    public static IServiceCollection AddStorefront(this IServiceCollection services, IConfiguration configuration,
        Action<IServiceCollection>? configureApiClients = null)
    {
        var options = new StorefrontOptions();
        configuration.GetSection("BackendApi").Bind(options);
        if (options.TimeoutSeconds is < 1 or > 120) throw new InvalidOperationException("BackendApi:TimeoutSeconds must be between 1 and 120.");
        if (configureApiClients is null && (!Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri)
            || baseUri.Scheme is not ("https" or "http") || !string.IsNullOrEmpty(baseUri.UserInfo)))
            throw new InvalidOperationException("Configure BackendApi:BaseUrl or supply API clients from the host.");
        services.AddSingleton(options);
        services.AddScoped<PublicDataCache>();
        services.AddScoped<CartStateService>();
        // Both hosts are WebAssembly: a scoped service lives for the whole app anyway, and a
        // singleton lets the host restore the session before the first render.
        services.AddSingleton<AuthSession>();
        services.AddHttpClient();
        services.AddSingleton<SessionRenewalService>();
        services.AddScoped<WishlistStateService>();
        services.AddScoped<CompareStateService>();
        services.AddScoped<UserPreferencesService>();
        services.AddScoped<Application.Localization.StorefrontText>();
        services.AddScoped<DeliveryAddressStateService>();
        if (configureApiClients is not null)
        {
            configureApiClients(services);
        }
        else
        {
            void Configure(HttpClient http)
            {
                http.BaseAddress = new Uri(options.BaseUrl!.TrimEnd('/') + "/");
                http.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
            }
            services.AddHttpClient(SessionRenewalService.ClientName, Configure);
            services.AddTransient<BearerTokenHandler>();
            services.AddHttpClient<AuthApiClient>(Configure).AddHttpMessageHandler<BearerTokenHandler>();
            services.AddHttpClient<IProductApiClient, ProductApiClient>(Configure).AddHttpMessageHandler<BearerTokenHandler>();
            services.AddHttpClient<ICategoryApiClient, CategoryApiClient>(Configure).AddHttpMessageHandler<BearerTokenHandler>();
            services.AddHttpClient<ICartApiClient, CartApiClient>(Configure).AddHttpMessageHandler<BearerTokenHandler>();
            services.AddHttpClient<CommerceApiClient>(Configure).AddHttpMessageHandler<BearerTokenHandler>();
            services.AddScoped<IPromotionApiClient>(s => s.GetRequiredService<CommerceApiClient>());
            services.AddScoped<IAdvertisingApiClient>(s => s.GetRequiredService<CommerceApiClient>());
            services.AddScoped<IAddressApiClient>(s => s.GetRequiredService<CommerceApiClient>());
            services.AddScoped<IDeliveryApiClient>(s => s.GetRequiredService<CommerceApiClient>());
            services.AddScoped<IOrderApiClient>(s => s.GetRequiredService<CommerceApiClient>());
            services.AddScoped<IAccountApiClient>(s => s.GetRequiredService<CommerceApiClient>());
            services.AddScoped<IWishlistApiClient>(s => s.GetRequiredService<CommerceApiClient>());
            services.AddScoped<IProductCommentApiClient>(s => s.GetRequiredService<CommerceApiClient>());
            services.AddScoped<IShippingApiClient>(s => s.GetRequiredService<CommerceApiClient>());
        }
        return services;
    }
}
