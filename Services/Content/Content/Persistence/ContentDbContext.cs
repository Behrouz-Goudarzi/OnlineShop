using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Content.Domain;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Content.Persistence;

internal sealed class ContentDbContext(DbContextOptions<ContentDbContext> options) : EfDbContext(options), IContentDbContext
{
    internal DbSet<ContentPage> Pages => Set<ContentPage>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var page = modelBuilder.Entity<ContentPage>();
        page.HasKey(x => x.Id);
        page.Property(x => x.Id).HasConversion(x => x.Value, x => new ContentPageId(x));
        page.Property(x => x.Title).HasMaxLength(200).IsRequired();
        page.Property(x => x.Slug).HasConversion(x => x.Value, x => ContentSlug.Create(x)).HasMaxLength(160).IsRequired();
        page.HasIndex(x => x.Slug).IsUnique();
        page.Property(x => x.Kind).HasConversion<int>(); page.Property(x => x.Status).HasConversion<int>(); page.Property(x => x.Placement).HasConversion<int>();
        page.HasIndex(x => new { x.Placement, x.ProductId, x.Status });
        page.Property(x => x.Body).IsRequired(); page.Property(x => x.Summary).HasMaxLength(500);
        page.Property(x => x.CoverImageUrl).HasMaxLength(1000); page.Property(x => x.SeoTitle).HasMaxLength(160); page.Property(x => x.SeoDescription).HasMaxLength(320);
    }
}
