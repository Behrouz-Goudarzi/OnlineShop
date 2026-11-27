using OnlineShop.Services.Cart.Seeding;
using OnlineShop.Services.Catalog.Seeding;
using OnlineShop.Services.Content.Seeding;
using OnlineShop.Services.Engagement.Seeding;
using OnlineShop.Services.Inventory.Seeding;
using OnlineShop.Services.SiteSettings.Seeding;

namespace OnlineShop.Api.Infrastructure.Seeding;

/// <summary>
/// Replaces the demo catalog and editorial content with the real assortment of a خوار و بار و خشکبار
/// shop and gives it an opening stock balance.
/// </summary>
/// <remarks>
/// Runs only when <c>Seed:StorefrontContent</c> is on and the applied seed version is behind, so a
/// restart never deletes what an editor changed. <c>Seed:StorefrontContentForce</c> re-runs the seed
/// on purpose. Each module writes in its own transaction; the version marker is written last, so a
/// failure leaves the seed pending and the next start retries it.
/// </remarks>
public static class StorefrontDataSeeder
{
    public static async Task RunAsync(IServiceProvider services, IConfiguration configuration, ILogger logger,
        CancellationToken cancellationToken = default)
    {
        if (!configuration.GetValue("Seed:StorefrontContent", false))
            return;

        var force = configuration.GetValue("Seed:StorefrontContentForce", false);
        var applied = await CatalogStorefrontSeeder.GetAppliedVersionAsync(services, cancellationToken);
        if (!force && applied >= CatalogStorefrontSeeder.CurrentVersion)
        {
            logger.LogInformation("Storefront content seed v{Version} is already applied.", applied);
            return;
        }

        logger.LogInformation("Seeding storefront catalog and content (applied version {Applied}, target {Target}).",
            applied, CatalogStorefrontSeeder.CurrentVersion);

        try
        {
            var catalog = await CatalogStorefrontSeeder.SeedAsync(services, cancellationToken);
            await ContentStorefrontSeeder.SeedAsync(services, catalog.ProductIds, cancellationToken);
            await InventoryStorefrontSeeder.SeedAsync(services, StockByProductId(catalog), cancellationToken);
            await CartStorefrontCleanup.ClearAsync(services, cancellationToken);
            await EngagementStorefrontCleanup.ClearAsync(services, cancellationToken);
            await SiteSettingsStorefrontSeeder.SeedAsync(services, cancellationToken);
            await CatalogStorefrontSeeder.MarkAppliedAsync(services, cancellationToken);

            logger.LogInformation("Storefront seed finished: {Products} products, {Categories} categories.",
                catalog.ProductIds.Count, catalog.CategoryIds.Count);
        }
        catch (Exception exception)
        {
            // A failed seed must not keep the shop offline: the marker stays unwritten and the next
            // start retries the whole replacement.
            logger.LogError(exception, "Storefront seed failed; it will be retried on the next start.");
        }
    }

    private static Dictionary<Guid, decimal> StockByProductId(CatalogSeedResult catalog) =>
        catalog.StockByProduct
            .Where(pair => catalog.ProductIds.ContainsKey(pair.Key))
            .ToDictionary(pair => catalog.ProductIds[pair.Key], pair => pair.Value);
}
