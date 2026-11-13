using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.SiteSettings.Domain;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.SiteSettings.Persistence;

internal sealed class SiteSettingsDbContext(DbContextOptions<SiteSettingsDbContext> options) : EfDbContext(options), ISiteSettingsDbContext
{
    internal DbSet<SiteSetting> Settings => Set<SiteSetting>();
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SiteSettingsDbContext).Assembly);
}
