using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Storefront.Infrastructure.Api;
using WebApp;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddWebApp(builder.Configuration);

var host = builder.Build();

// Exchange the stored refresh token for a fresh access token before the first render, so a page
// reload keeps the signed-in user instead of flashing the login screen.
try
{
    await host.Services.GetRequiredService<SessionRenewalService>().InitializeAsync();
}
catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or System.Text.Json.JsonException)
{
    // A failed restore must never block the storefront from starting; the visitor is simply
    // signed out and can sign in again.
}

await host.RunAsync();
