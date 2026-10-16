using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Content.Features;
using OnlineShop.Services.Content.Persistence;

namespace OnlineShop.Services.Content;
public static class Registration
{
    public static IServiceCollection AddContentPersistence(this IServiceCollection services, Action<DbContextOptionsBuilder> configure) { services.AddDbContext<ContentDbContext>(configure); return services; }
    public static IEndpointRouteBuilder MapContentEndpoints(this IEndpointRouteBuilder endpoints) => endpoints.MapContentFeatureEndpoints();
}
