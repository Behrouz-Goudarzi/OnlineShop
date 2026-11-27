using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Content.Features;
using OnlineShop.Services.Content.Features.Pages.Queries.GetPageSnapshot;
using OnlineShop.Services.Content.Persistence;
using OnlineShop.Shared.Contracts;
using FluentValidation;

namespace OnlineShop.Services.Content;
public static class Registration
{
    public static IServiceCollection AddContentPersistence(this IServiceCollection services, Action<DbContextOptionsBuilder> configure)
    { services.AddDbContext<ContentDbContext>(configure); services.AddScoped<IContentDbContext>(p => p.GetRequiredService<ContentDbContext>()); return services; }
    public static IServiceCollection AddContentFeatures(this IServiceCollection services) { services.AddValidatorsFromAssembly(typeof(Registration).Assembly, includeInternalTypes: true); services.AddScoped<IContentPageSnapshotReader, ContentPageSnapshotReader>(); return services; }
    public static IEndpointRouteBuilder MapContentCommands(this IEndpointRouteBuilder endpoints) => endpoints.MapContentCommandEndpoints();
    public static IEndpointRouteBuilder MapContentQueries(this IEndpointRouteBuilder endpoints) => endpoints.MapContentQueryEndpoints();
    public static IEndpointRouteBuilder MapContentEndpoints(this IEndpointRouteBuilder endpoints) => endpoints.MapContentCommands().MapContentQueries();
}
