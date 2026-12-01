using Microsoft.AspNetCore.Hosting;

namespace OnlineShop.Integration.Tests.Infrastructure;

internal sealed class SecurityHeadersFactory : TestApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseEnvironment("Production");
    }
}
