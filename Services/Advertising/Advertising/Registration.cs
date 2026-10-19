using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Advertising.Features;
using OnlineShop.Services.Advertising.Persistence;

namespace OnlineShop.Services.Advertising;

public static class Registration
{
    public static IServiceCollection AddAdvertisingPersistence(this IServiceCollection services, Action<DbContextOptionsBuilder> configure)
    { services.AddDbContext<AdvertisingDbContext>(configure); services.AddScoped<IAdvertisingDbContext>(p => p.GetRequiredService<AdvertisingDbContext>()); return services; }
    public static IServiceCollection AddAdvertisingFeatures(this IServiceCollection services)
    { services.AddValidatorsFromAssembly(typeof(Registration).Assembly, includeInternalTypes: true); return services; }
    public static IEndpointRouteBuilder MapAdvertisingEndpoints(this IEndpointRouteBuilder endpoints) => endpoints.MapAdvertisingApiEndpoints();
}
