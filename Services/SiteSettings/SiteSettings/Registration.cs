using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.SiteSettings.Features.Settings;
using OnlineShop.Services.SiteSettings.Persistence;

namespace OnlineShop.Services.SiteSettings;

public static class Registration
{
    public static IServiceCollection AddSiteSettingsPersistence(this IServiceCollection services, Action<DbContextOptionsBuilder> configure)
    {
        services.AddDbContext<SiteSettingsDbContext>(configure);
        services.AddScoped<ISiteSettingsDbContext>(p => p.GetRequiredService<SiteSettingsDbContext>());
        return services;
    }

    public static IServiceCollection AddSiteSettingsFeatures(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(Registration).Assembly, includeInternalTypes: true);
        return services;
    }

    public static IEndpointRouteBuilder MapSiteSettingsCommands(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapSiteSettingsCommandEndpoints();

    public static IEndpointRouteBuilder MapSiteSettingsQueries(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapSiteSettingsQueryEndpoints();

    public static IEndpointRouteBuilder MapSiteSettingsEndpoints(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapSiteSettingsCommands().MapSiteSettingsQueries();
}
