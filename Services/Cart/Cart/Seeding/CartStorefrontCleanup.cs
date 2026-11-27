using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.Cart.Persistence;

namespace OnlineShop.Services.Cart.Seeding;

/// <summary>
/// A cart line keeps a snapshot of the product it was added from. When the catalog is replaced every
/// snapshot points at a product that no longer exists, so the lines are cleared before the new
/// assortment is published; otherwise checkout would fail on a line nobody can fix.
/// </summary>
public static class CartStorefrontCleanup
{
    public static async Task ClearAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<CartDbContext>();
        await db.Database.ExecuteSqlRawAsync("DELETE FROM [Cart].[CartLines];", cancellationToken);
    }
}
