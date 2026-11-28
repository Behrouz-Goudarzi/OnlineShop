using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OnlineShop.Services.Catalog.Persistence;
using OnlineShop.Shared.Seedwork.Text;

namespace OnlineShop.Services.Catalog.Seeding;

/// <summary>
/// §10: products created before the slug column existed carry an empty address. This runs once on
/// startup, fills only the empty ones from the name, and leaves every product that already has an
/// address alone — an idempotent backfill, not a rewrite. It never touches an order, which stores the
/// product id and not the slug.
/// </summary>
public static class ProductSlugBackfill
{
    private const int BatchSize = 500;

    public static async Task RunAsync(IServiceProvider services, ILogger logger,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var pending = await db.Products
            .Where(product => product.Slug == "")
            .Take(BatchSize)
            .ToListAsync(cancellationToken);
        if (pending.Count == 0) return;

        foreach (var product in pending) product.SetSlugFromName();
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Catalog: filled {Count} empty product slugs.", pending.Count);
    }
}
