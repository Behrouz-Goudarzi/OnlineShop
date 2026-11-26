using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Content.Domain;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Content.Persistence;

internal sealed class ContentDbContext(DbContextOptions<ContentDbContext> options) : EfDbContext(options), IContentDbContext
{
    internal DbSet<ContentPage> Pages => Set<ContentPage>();
    internal DbSet<Story> Stories => Set<Story>();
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

        var story = modelBuilder.Entity<Story>();
        story.HasKey(x => x.Id);
        story.Property(x => x.Id).HasConversion(x => x.Value, x => new StoryId(x));
        story.Property(x => x.Title).HasMaxLength(200).IsRequired();
        story.Property(x => x.Slug).HasConversion(x => x.Value, x => ContentSlug.Create(x)).HasMaxLength(160).IsRequired();
        story.HasIndex(x => x.Slug).IsUnique();
        story.Property(x => x.Status).HasConversion<int>();
        story.Property(x => x.Summary).HasMaxLength(500);
        story.Property(x => x.CoverImageUrl).HasMaxLength(1000);
        story.Property(x => x.MusicUrl).HasMaxLength(1000);
        story.HasIndex(x => new { x.Status, x.SortOrder });
        story.HasMany(x => x.Slides).WithOne().HasForeignKey(x => x.StoryId).OnDelete(DeleteBehavior.Cascade);
        story.HasMany(x => x.Products).WithOne().HasForeignKey(x => x.StoryId).OnDelete(DeleteBehavior.Cascade);

        var slide = modelBuilder.Entity<StorySlide>();
        slide.HasKey(x => x.Id);
        slide.Property(x => x.Id).ValueGeneratedNever();
        slide.Property(x => x.Kind).HasConversion<int>();
        slide.Property(x => x.MediaUrl).HasMaxLength(1000).IsRequired();
        slide.Property(x => x.Caption).HasMaxLength(300);

        var storyProduct = modelBuilder.Entity<StoryProduct>();
        storyProduct.HasKey(x => new { x.StoryId, x.ProductId });
        storyProduct.HasIndex(x => x.ProductId);
    }
}
