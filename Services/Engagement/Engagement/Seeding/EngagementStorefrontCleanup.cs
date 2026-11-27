using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.Engagement.Persistence;

namespace OnlineShop.Services.Engagement.Seeding;

/// <summary>
/// Favorites and comments are keyed by catalog product id. Replacing the catalog leaves them
/// pointing at products that no longer exist, so they are cleared together with it.
/// </summary>
public static class EngagementStorefrontCleanup
{
    public static async Task ClearAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<EngagementDbContext>();
        await db.Database.ExecuteSqlRawAsync("DELETE FROM [Engagement].[CustomerFavorites];", cancellationToken);
        await db.Database.ExecuteSqlRawAsync("DELETE FROM [Engagement].[ProductComments];", cancellationToken);
    }
}
