using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.Entities;
using OnlineShop.Services.Catalog.Domain.Products.Enumerations;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Services.Catalog.Domain.Products.ValueObjects;
using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Catalog.Persistence.Configurations.Products;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products", "Catalog");
        builder.HasKey(product => product.Id);
        builder.Property(product => product.Id)
            .HasConversion(id => id.Value, value => new ProductId(value))
            .ValueGeneratedNever();

        builder.Property(product => product.Name).HasMaxLength(200).IsRequired();
        builder.Property(product => product.Description).HasMaxLength(4000).IsRequired();
        builder.Property(product => product.Status)
            .HasConversion(status => status.Id, value => Enumeration.FromValue<ProductStatus>(value))
            .IsRequired();

        builder.OwnsOne(product => product.PricingPolicy, pricing =>
        {
            pricing.Property(policy => policy.SalesUnit)
                .HasConversion(unit => unit.Id, value => Enumeration.FromValue<SalesUnit>(value))
                .IsRequired();
            pricing.Property(policy => policy.PricePerUnit).HasPrecision(18, 4).IsRequired();
            pricing.Property(policy => policy.MinimumOrderQuantity).HasPrecision(18, 4).IsRequired();
            pricing.Property(policy => policy.OrderIncrement).HasPrecision(18, 4).IsRequired();

            pricing.OwnsMany(policy => policy.DiscountTiers, tier =>
            {
                tier.ToTable("ProductQuantityDiscountTiers", "Catalog");
                tier.WithOwner().HasForeignKey("ProductId");
                tier.Property<int>("Id");
                tier.HasKey("ProductId", "Id");
                tier.Property(discount => discount.MinimumQuantity).HasPrecision(18, 4).IsRequired();
                tier.Property(discount => discount.Percentage).HasPrecision(5, 2).IsRequired();
            });
        });

        builder.HasMany(product => product.Images)
            .WithOne()
            .HasForeignKey("ProductId")
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(product => product.BundleItems)
            .WithOne()
            .HasForeignKey("ProductId")
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(product => product.PriceHistory)
            .WithOne()
            .HasForeignKey("ProductId")
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(product => product.DiscountPolicies)
            .WithOne()
            .HasForeignKey("ProductId")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(product => product.Images).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(product => product.BundleItems).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(product => product.PriceHistory).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(product => product.DiscountPolicies).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class ProductImageConfiguration : IEntityTypeConfiguration<ProductImage>
{
    public void Configure(EntityTypeBuilder<ProductImage> builder)
    {
        builder.ToTable("ProductImages", "Catalog");
        builder.HasKey(image => image.Id);
        builder.Property(image => image.Id)
            .HasConversion(id => id.Value, value => new ProductImageId(value))
            .ValueGeneratedNever();
        builder.Property(image => image.Url).HasMaxLength(2048).IsRequired();
        builder.Property(image => image.AlternativeText).HasMaxLength(500).IsRequired();
        builder.Property(image => image.DisplayOrder).IsRequired();
        builder.Property(image => image.IsDefault).IsRequired();
        builder.HasIndex("ProductId", nameof(ProductImage.IsDefault));
    }
}

internal sealed class BundleItemConfiguration : IEntityTypeConfiguration<BundleItem>
{
    public void Configure(EntityTypeBuilder<BundleItem> builder)
    {
        builder.ToTable("ProductBundleItems", "Catalog");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id)
            .ValueGeneratedNever();
        builder.Property(item => item.ProductId)
            .HasConversion(id => id.Value, value => new ProductId(value))
            .IsRequired();
        builder.Property(item => item.Quantity).HasPrecision(18, 4).IsRequired();
    }
}

internal sealed class ProductPriceHistoryConfiguration : IEntityTypeConfiguration<ProductPriceHistory>
{
    public void Configure(EntityTypeBuilder<ProductPriceHistory> builder)
    {
        builder.ToTable("ProductPriceHistory", "Catalog");
        builder.HasKey(history => history.Id);
        builder.Property(history => history.Id)
            .HasConversion(id => id.Value, value => new ProductPriceHistoryId(value))
            .ValueGeneratedNever();
        builder.Property(history => history.SalesUnit)
            .HasConversion(unit => unit.Id, value => Enumeration.FromValue<SalesUnit>(value))
            .IsRequired();
        builder.Property(history => history.PricePerUnit).HasPrecision(18, 4).IsRequired();
        builder.Property(history => history.EffectiveFrom).IsRequired();
        builder.Property(history => history.Reason).HasMaxLength(500).IsRequired();
        builder.HasIndex("ProductId", nameof(ProductPriceHistory.EffectiveFrom));
    }
}

internal sealed class DiscountPolicyConfiguration : IEntityTypeConfiguration<DiscountPolicy>
{
    public void Configure(EntityTypeBuilder<DiscountPolicy> builder)
    {
        builder.ToTable("ProductDiscountPolicies", "Catalog");
        builder.HasKey(policy => policy.Id);
        builder.Property(policy => policy.Id)
            .HasConversion(id => id.Value, value => new DiscountPolicyId(value))
            .ValueGeneratedNever();
        builder.Property(policy => policy.Name).HasMaxLength(200).IsRequired();
        builder.Property(policy => policy.Kind)
            .HasConversion(kind => kind.Id, value => Enumeration.FromValue<DiscountPolicyKind>(value))
            .IsRequired();
        builder.Property(policy => policy.Type)
            .HasConversion(type => type.Id, value => Enumeration.FromValue<DiscountType>(value))
            .IsRequired();
        builder.Property(policy => policy.Value).HasPrecision(18, 4).IsRequired();
        builder.Property(policy => policy.MinimumQuantity).HasPrecision(18, 4);
        builder.Property(policy => policy.StartsAt).IsRequired();
        builder.Property(policy => policy.EndsAt);
        builder.Property(policy => policy.Priority).IsRequired();
        builder.Property(policy => policy.IsStackable).IsRequired();
        builder.HasIndex("ProductId", nameof(DiscountPolicy.StartsAt), nameof(DiscountPolicy.EndsAt));
    }
}
