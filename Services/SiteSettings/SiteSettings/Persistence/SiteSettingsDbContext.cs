using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.SiteSettings.Domain;
namespace OnlineShop.Services.SiteSettings.Persistence;
public sealed class SiteSettingsDbContext(DbContextOptions<SiteSettingsDbContext> options) : DbContext(options)
{
    public DbSet<SiteSetting> Settings => Set<SiteSetting>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var e = modelBuilder.Entity<SiteSetting>(); e.HasKey(x => x.Id);
        e.Property(x => x.SiteName).HasMaxLength(120).IsRequired(); e.Property(x => x.SiteDescription).HasMaxLength(500).IsRequired();
        foreach (var p in new[] { "LogoUrl", "FaviconUrl", "DefaultTitle", "DefaultMetaDescription", "DefaultKeywords", "CanonicalBaseUrl", "OpenGraphImageUrl", "TwitterHandle", "InstagramUrl", "TelegramUrl", "SupportPhone", "SupportEmail", "Address", "MaintenanceMessage" }) e.Property(p).HasMaxLength(2000);
        e.Property(x => x.HeadScripts).HasMaxLength(20000); e.Property(x => x.BodyStartScripts).HasMaxLength(20000); e.Property(x => x.BodyEndScripts).HasMaxLength(20000);
        e.Property(x => x.ScriptsUpdatedByUserId);
        e.HasData(new SiteSetting());
    }
}
