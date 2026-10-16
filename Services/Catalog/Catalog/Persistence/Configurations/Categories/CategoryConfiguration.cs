using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Catalog.Domain.Categories;
using OnlineShop.Services.Catalog.Domain.Categories.StronglyTypeds;
using OnlineShop.Services.Catalog.Domain.Categories.ValueObjects;

namespace OnlineShop.Services.Catalog.Persistence.Configurations.Categories;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories", "Catalog");
        builder.HasKey(category => category.Id);
        builder.Property(category => category.Id)
            .HasConversion(id => id.Value, value => new CategoryId(value))
            .ValueGeneratedNever();
        builder.Property(category => category.Name).HasMaxLength(160).IsRequired();
        builder.Property(category => category.Description).HasMaxLength(1000);
        builder.Property(category => category.ParentId)
            .HasConversion(id => id.HasValue ? id.Value.Value : (Guid?)null,
                value => value.HasValue ? new CategoryId(value.Value) : null);
        builder.Property(category => category.DisplayOrder).IsRequired();
        builder.Property(category => category.IsActive).IsRequired();
        builder.HasIndex(category => new { category.ParentId, category.DisplayOrder });

        builder.OwnsOne(category => category.Slug, slug =>
        {
            slug.Property(value => value.Value).HasColumnName("Slug").HasMaxLength(120).IsRequired();
            slug.HasIndex(value => value.Value).IsUnique();
        });
        builder.OwnsOne(category => category.Icon, icon =>
        {
            icon.Property(value => value.Value).HasColumnName("Icon").HasMaxLength(64).IsRequired();
        });
        builder.OwnsOne(category => category.Image, image =>
        {
            image.Property(value => value.Url).HasColumnName("ImageUrl").HasMaxLength(2048);
            image.Property(value => value.AlternativeText).HasColumnName("ImageAlternativeText").HasMaxLength(500);
        });
    }
}
