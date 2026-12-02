using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.SiteSettings.Domain;
using OnlineShop.Services.SiteSettings.Domain.Settings.StronglyTypeds;

namespace OnlineShop.Services.SiteSettings.Persistence.Configurations.Settings;

internal sealed class SiteSettingConfiguration : IEntityTypeConfiguration<SiteSetting>
{
    public void Configure(EntityTypeBuilder<SiteSetting> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(x => x.Value, x => new SiteSettingId(x)).ValueGeneratedNever();
        builder.Property(x => x.SiteName).HasMaxLength(120).IsRequired();
        builder.Property(x => x.SiteDescription).HasMaxLength(500).IsRequired();
        foreach (var p in new[] { "LogoUrl", "FaviconUrl", "DefaultTitle", "DefaultMetaDescription", "DefaultKeywords", "CanonicalBaseUrl", "OpenGraphImageUrl", "TwitterHandle", "InstagramUrl", "TelegramUrl", "SupportPhone", "SupportEmail", "Address", "MaintenanceMessage" })
            builder.Property(p).HasMaxLength(2000);
        builder.Property(x => x.HeadScripts).HasMaxLength(20000);
        builder.Property(x => x.BodyStartScripts).HasMaxLength(20000);
        builder.Property(x => x.BodyEndScripts).HasMaxLength(20000);
        foreach (var p in new[] { "ContactPageTitle", "RulesPageTitle" })
            builder.Property(p).HasMaxLength(200);
        foreach (var p in new[] { "ContactPageContent", "RulesPageContent" })
            builder.Property(p).HasMaxLength(20000);
        foreach (var p in new[] { "AboutTitle", "ContactPageTitle", "RulesPageTitle" })
            builder.Property(p).HasMaxLength(200);
        builder.Property(x => x.AboutSubtitle).HasMaxLength(500);
        builder.Property(x => x.AboutHeroImageUrl).HasMaxLength(2000);
        builder.Property(x => x.AboutBody).HasMaxLength(20000);
        builder.Property(x => x.AboutHighlights).HasMaxLength(4000);
        builder.Property(x => x.HeroEyebrow).HasMaxLength(200);
        builder.Property(x => x.HeroTitle).HasMaxLength(200);
        builder.Property(x => x.HeroSubtitle).HasMaxLength(500);
        builder.Property(x => x.HeroImageUrl).HasMaxLength(2000);
        builder.Property(x => x.TrustBadgeEnabled).HasDefaultValue(false);
        builder.Property(x => x.TrustBadgeScriptUrl).HasMaxLength(2000);
        builder.Property(x => x.ScriptsUpdatedByUserId);
        builder.HasData(new SiteSetting());
    }
}
