using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.Entities;
using OnlineShop.Services.Catalog.Domain.Products.Enumerations;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Services.Catalog.Domain.Products.ValueObjects;
using OnlineShop.Services.Catalog.Domain.Categories.StronglyTypeds;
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
        builder.Property(product => product.CategoryId)
            .HasConversion(id => id.HasValue ? id.Value.Value : (Guid?)null,
                value => value.HasValue ? new CategoryId(value.Value) : null);
        builder.HasIndex(product => product.CategoryId);
        builder.Property(product => product.Status)
            .HasConversion(status => status.Id, value => Enumeration.FromValue<ProductStatus>(value))
            .IsRequired();
        // D-06: the return policy is a catalog fact, copied onto the order line when the order is placed.
        builder.Property(product => product.NonReturnable).HasDefaultValue(false).IsRequired();
        // §10: the search and sharing fields. The slug is not null because every product derives one
        // from its name; the rest are optional.
        builder.Property(product => product.Slug).HasMaxLength(220).HasDefaultValue("").IsRequired();
        builder.HasIndex(product => product.Slug);
        builder.Property(product => product.Sku).HasMaxLength(64);
        builder.Property(product => product.Brand).HasMaxLength(120);
        builder.Property(product => product.SeoTitle).HasMaxLength(200);
        builder.Property(product => product.SeoDescription).HasMaxLength(400);
        builder.Property(product => product.CanonicalUrl).HasMaxLength(400);

        builder.OwnsOne(product => product.PricingPolicy, pricing =>
        {
            pricing.Ignore(policy => policy.DefaultWeightGrams);
            pricing.Ignore(policy => policy.WeightStepGrams);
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
                tier.Property<ProductId>("ProductId")
                    .HasConversion(id => id.Value, value => new ProductId(value));
                tier.Property<int>("Id");
                tier.HasKey("ProductId", "Id");
                tier.Property(discount => discount.MinimumQuantity).HasPrecision(18, 4).IsRequired();
                tier.Property(discount => discount.Percentage).HasPrecision(5, 2).IsRequired();
            });
        });

        builder.HasMany(product => product.Images)
            .WithOne()
            .HasForeignKey("CatalogProductId")
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(product => product.Barcodes)
            .WithOne()
            .HasForeignKey(barcode => barcode.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(product => product.BundleItems)
            .WithOne()
            .HasForeignKey("CatalogProductId")
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(product => product.PriceHistory)
            .WithOne()
            .HasForeignKey("CatalogProductId")
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(product => product.DiscountPolicies)
            .WithOne()
            .HasForeignKey("CatalogProductId")
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(product => product.RelatedProducts)
            .WithOne()
            .HasForeignKey("CatalogProductId")
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(product => product.SlugHistory)
            .WithOne()
            .HasForeignKey("CatalogProductId")
            .OnDelete(DeleteBehavior.Cascade);

        builder.OwnsMany(product => product.Tags, tag =>
        {
            tag.ToTable("ProductTags", "Catalog");
            tag.WithOwner().HasForeignKey("ProductId");
            tag.Property<ProductId>("ProductId")
                .HasConversion(id => id.Value, value => new ProductId(value));
            tag.Property<int>("Id");
            tag.HasKey("ProductId", "Id");
            tag.Property(value => value.Value).HasMaxLength(64).IsRequired();
            tag.HasIndex("ProductId", nameof(ProductTag.Value)).IsUnique();
        });

        builder.Navigation(product => product.Images).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(product => product.BundleItems).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(product => product.PriceHistory).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(product => product.DiscountPolicies).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(product => product.Tags).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(product => product.RelatedProducts).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(product => product.SlugHistory).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class ProductSlugHistoryConfiguration : IEntityTypeConfiguration<ProductSlugHistory>
{
    public void Configure(EntityTypeBuilder<ProductSlugHistory> builder)
    {
        builder.ToTable("ProductSlugHistory", "Catalog");
        builder.HasKey(history => history.Id);
        builder.Property(history => history.Id).ValueGeneratedNever();
        builder.Property(history => history.ProductId)
            .HasConversion(id => id.Value, value => new ProductId(value))
            .IsRequired();
        builder.Property(history => history.Slug).HasMaxLength(220).IsRequired();
        builder.Property(history => history.RetiredAt).IsRequired();
        builder.Property<ProductId>("CatalogProductId")
            .HasConversion(id => id.Value, value => new ProductId(value));
        // One retired address belongs to one product and is never handed to another one.
        builder.HasIndex(history => history.Slug).IsUnique();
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
        builder.Property<ProductId>("CatalogProductId")
            .HasConversion(id => id.Value, value => new ProductId(value));
        builder.HasIndex("CatalogProductId", nameof(ProductImage.IsDefault));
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
        builder.Property<ProductId>("CatalogProductId")
            .HasConversion(id => id.Value, value => new ProductId(value));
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
        builder.Property<ProductId>("CatalogProductId")
            .HasConversion(id => id.Value, value => new ProductId(value));
        builder.HasIndex("CatalogProductId", nameof(ProductPriceHistory.EffectiveFrom));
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
        builder.Property<ProductId>("CatalogProductId")
            .HasConversion(id => id.Value, value => new ProductId(value));
        builder.HasIndex("CatalogProductId", nameof(DiscountPolicy.StartsAt), nameof(DiscountPolicy.EndsAt));
    }
}

internal sealed class RelatedProductConfiguration : IEntityTypeConfiguration<RelatedProduct>
{
    public void Configure(EntityTypeBuilder<RelatedProduct> builder)
    {
        builder.ToTable("RelatedProducts", "Catalog");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.ProductId)
            .HasConversion(id => id.Value, value => new ProductId(value))
            .IsRequired();
        builder.Property(item => item.Kind)
            .HasConversion(kind => kind.Id, value => Enumeration.FromValue<RelatedProductKind>(value))
            .IsRequired();
        builder.Property(item => item.DisplayOrder).IsRequired();
        builder.Property<ProductId>("CatalogProductId")
            .HasConversion(id => id.Value, value => new ProductId(value));
        builder.HasIndex("CatalogProductId", nameof(RelatedProduct.Kind), nameof(RelatedProduct.DisplayOrder));
        builder.HasIndex("CatalogProductId", nameof(RelatedProduct.ProductId), nameof(RelatedProduct.Kind)).IsUnique();
    }
}
