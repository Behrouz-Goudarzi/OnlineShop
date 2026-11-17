using BackOffice;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using BackOffice.Data;
using System.Net.Http.Headers;
using OnlineShop.Storefront.Application.State;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var apiBaseUrl = builder.Configuration["BackendApi:BaseUrl"] ?? "https://localhost:7126/";
builder.Services.AddScoped<AuthSession>();
builder.Services.AddScoped(_ => new BackOfficeBearerHandler(_.GetRequiredService<AuthSession>()) { InnerHandler = new HttpClientHandler() });
builder.Services.AddScoped(_ => new HttpClient(_.GetRequiredService<BackOfficeBearerHandler>()) { BaseAddress = new Uri(apiBaseUrl), DefaultRequestHeaders = { Accept = { new MediaTypeWithQualityHeaderValue("application/json") } } });
builder.Services.AddScoped<AuthApiClient>();
builder.Services.AddScoped<CatalogApiClient>();
builder.Services.AddScoped<UploadsApiClient>();
builder.Services.AddScoped<InventoryApiClient>();
builder.Services.AddScoped<AccountingApiClient>();
builder.Services.AddScoped<OrdersApiClient>();
builder.Services.AddScoped<PaymentsApiClient>();
builder.Services.AddScoped<EngagementApiClient>();
    builder.Services.AddScoped<ContentApiClient>();
    builder.Services.AddScoped<AdvertisingApiClient>();
    builder.Services.AddScoped<ShippingApiClient>();
    builder.Services.AddScoped<SiteSettingsApiClient>();
builder.Services.AddScoped<BackOfficeDemoStore>();

await builder.Build().RunAsync();
