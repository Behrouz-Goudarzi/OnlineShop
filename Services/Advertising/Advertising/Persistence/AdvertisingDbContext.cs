using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Advertising.Domain;

namespace OnlineShop.Services.Advertising.Persistence;

internal sealed class AdvertisingDbContext(DbContextOptions<AdvertisingDbContext> options) : DbContext(options), IAdvertisingDbContext
{
    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<AdvertisingPolicy> Policies => Set<AdvertisingPolicy>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var campaign = modelBuilder.Entity<Campaign>();
        campaign.HasKey(x => x.Id); campaign.Property(x => x.Name).HasMaxLength(120).IsRequired(); campaign.Property(x => x.Title).HasMaxLength(200).IsRequired();
        campaign.Property(x => x.Description).HasMaxLength(2000); campaign.Property(x => x.ImageUrl).HasMaxLength(1000); campaign.Property(x => x.TargetUrl).HasMaxLength(1000).IsRequired();
        campaign.Property(x => x.Placement).HasConversion<int>(); campaign.Property(x => x.Status).HasConversion<int>();
        campaign.HasIndex(x => new { x.Placement, x.Status, x.Priority });
        var policy = modelBuilder.Entity<AdvertisingPolicy>(); policy.HasKey(x => x.Id); policy.HasData(new AdvertisingPolicy());
    }
}
