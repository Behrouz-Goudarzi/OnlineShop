using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.Entities;
using OnlineShop.Services.Catalog.Domain.Categories;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Persistence;

// Owned value objects (Money-like policies, tiers, tags, slugs, icons, images) have no DbSet by EF rules.
internal sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : EfDbContext(options), ICatalogDbContext
{
    internal DbSet<Product> Products => Set<Product>();
    internal DbSet<ProductImage> ProductImages => Set<ProductImage>();
    internal DbSet<BundleItem> BundleItems => Set<BundleItem>();
    internal DbSet<ProductPriceHistory> ProductPriceHistories => Set<ProductPriceHistory>();
    internal DbSet<DiscountPolicy> DiscountPolicies => Set<DiscountPolicy>();
    internal DbSet<RelatedProduct> RelatedProducts => Set<RelatedProduct>();
    internal DbSet<Category> Categories => Set<Category>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CatalogDbContext).Assembly);
}
