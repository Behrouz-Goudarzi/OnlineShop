using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace OnlineShop.Shared.Seedwork.Web;

public static class Registration
{
    public static IServiceCollection AddSeedworkExceptionHandling(this IServiceCollection services)
    {
        services.AddProblemDetails();
        services.AddExceptionHandler<SeedworkExceptionHandler>();
        return services;
    }

    public static IHostBuilder UseSeedworkSerilog(this IHostBuilder hostBuilder) =>
        hostBuilder.UseSerilog((_, _, loggerConfiguration) => loggerConfiguration
            .Enrich.FromLogContext()
            .WriteTo.Console());

    public static WebApplication UseSeedworkExceptionHandling(this WebApplication app)
    {
        app.UseExceptionHandler();
        return app;
    }
}
