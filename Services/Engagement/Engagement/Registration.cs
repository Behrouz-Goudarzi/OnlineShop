using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.Engagement.Features;
using OnlineShop.Services.Engagement.Persistence;

namespace OnlineShop.Services.Engagement;

public static class Registration
{
    public static IServiceCollection AddEngagementPersistence(this IServiceCollection services, Action<DbContextOptionsBuilder> configure)
    { services.AddDbContext<EngagementDbContext>(configure); services.AddScoped<IEngagementDbContext>(p => p.GetRequiredService<EngagementDbContext>()); return services; }
    public static IEndpointRouteBuilder MapEngagementEndpoints(this IEndpointRouteBuilder endpoints)
    { endpoints.MapEngagementFeatureEndpoints(); return endpoints; }
}
