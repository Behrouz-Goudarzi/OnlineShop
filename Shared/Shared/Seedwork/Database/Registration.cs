using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace OnlineShop.Shared.Seedwork.Database;

public static class Registration
{
    public static IServiceCollection AddSeedworkDbContext<TDbContext>(
        this IServiceCollection services,
        Action<DbContextOptionsBuilder> configureOptions)
        where TDbContext : DbContext, IReadDbContext, IWriteDbContext
    {
        ArgumentNullException.ThrowIfNull(configureOptions);

        services.AddDbContext<TDbContext>(configureOptions);
        services.AddScoped<IReadDbContext>(provider => provider.GetRequiredService<TDbContext>());
        services.AddScoped<IWriteDbContext>(provider => provider.GetRequiredService<TDbContext>());
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<TDbContext>());
        return services;
    }
}
