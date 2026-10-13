using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Persistence;

public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : EfDbContext(options)
{
    // Only aggregate roots are exposed as DbSets. Child entities are reached through Product.
    internal DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CatalogDbContext).Assembly);
}
