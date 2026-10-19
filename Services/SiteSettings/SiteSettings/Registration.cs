using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.SiteSettings.Features;
using OnlineShop.Services.SiteSettings.Persistence;
namespace OnlineShop.Services.SiteSettings;
public static class Registration
{
    public static IServiceCollection AddSiteSettingsPersistence(this IServiceCollection services, Action<DbContextOptionsBuilder> configure) => services.AddDbContext<SiteSettingsDbContext>(configure);
    public static IEndpointRouteBuilder MapSiteSettingsEndpoints(this IEndpointRouteBuilder endpoints) => endpoints.MapSiteSettingsApi();
}
