using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.Audit.Features.AuditEntries;
using OnlineShop.Services.Audit.Features.AuditEntries.Queries.ListAuditEntries;
using OnlineShop.Services.Audit.Persistence;

namespace OnlineShop.Services.Audit;

public static class Registration
{
    public static IServiceCollection AddAuditPersistence(this IServiceCollection services, Action<DbContextOptionsBuilder> configure)
    {
        services.AddDbContext<AuditDbContext>(configure);
        services.AddScoped<IAuditDbContext>(provider => provider.GetRequiredService<AuditDbContext>());
        services.AddScoped<IAuditWriter, AuditWriter>();
        return services;
    }

    public static IEndpointRouteBuilder MapAuditEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // Reading the trail is an administrator action; writing it happens in the API host.
        var admin = endpoints.MapGroup("").RequireAuthorization("AdminOnly");
        admin.MapListAuditEntriesEndpoint();
        return endpoints;
    }
}
