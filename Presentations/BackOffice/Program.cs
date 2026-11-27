using BackOffice;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using BackOffice.Data;
using System.Net.Http.Headers;
using OnlineShop.Storefront.Application.State;
using OnlineShop.Storefront.Infrastructure.Api;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var apiBaseUrl = builder.Configuration["BackendApi:BaseUrl"] ?? "https://localhost:7126/";
if (!Uri.TryCreate(apiBaseUrl, UriKind.Absolute, out var apiUri)
    || (apiUri.Scheme != Uri.UriSchemeHttps && apiUri.Host is not ("localhost" or "127.0.0.1")))
    throw new InvalidOperationException("BackendApi:BaseUrl must be an absolute HTTPS URL.");
OnlineShop.Storefront.Components.UI.SfMedia.BaseUrl = apiBaseUrl;
builder.Services.AddSingleton<ITokenStorage, LocalStorageTokenStorage>();
builder.Services.AddSingleton<AuthSession>();
builder.Services.AddHttpClient(SessionRenewalService.ClientName, client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(20);
});
builder.Services.AddSingleton<SessionRenewalService>();
builder.Services.AddScoped(_ => new BackOfficeBearerHandler(_.GetRequiredService<AuthSession>(), _.GetRequiredService<SessionRenewalService>()) { InnerHandler = new HttpClientHandler() });
builder.Services.AddScoped(_ => new HttpClient(_.GetRequiredService<BackOfficeBearerHandler>()) { BaseAddress = new Uri(apiBaseUrl), DefaultRequestHeaders = { Accept = { new MediaTypeWithQualityHeaderValue("application/json") } } });
builder.Services.AddScoped<BackOffice.Data.AuthApiClient>();
builder.Services.AddScoped<CatalogApiClient>();
builder.Services.AddScoped<UploadsApiClient>();
builder.Services.AddScoped<InventoryApiClient>();
builder.Services.AddScoped<AccountingApiClient>();
builder.Services.AddScoped<OrdersApiClient>();
builder.Services.AddScoped<PaymentsApiClient>();
builder.Services.AddScoped<EngagementApiClient>();
    builder.Services.AddScoped<ContentApiClient>();
builder.Services.AddScoped<StoriesApiClient>();
    builder.Services.AddScoped<AdvertisingApiClient>();
    builder.Services.AddScoped<ShippingApiClient>();
    builder.Services.AddScoped<SiteSettingsApiClient>();
builder.Services.AddScoped<BackOfficeDemoStore>();
builder.Services.AddSingleton<SessionRoles>();

var host = builder.Build();

// Restore the admin session from the stored refresh token before the router renders, so a page
// reload does not bounce the operator back to the login page.
try
{
    await host.Services.GetRequiredService<SessionRenewalService>().InitializeAsync();
}
catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or System.Text.Json.JsonException)
{
    // A failed restore must never block the admin panel from starting; the operator can sign in again.
}

await host.RunAsync();
