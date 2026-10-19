using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace OnlineShop.Services.Shipping.Persistence;

internal sealed class ShippingDbContextFactory : IDesignTimeDbContextFactory<ShippingDbContext>
{
    public ShippingDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<ShippingDbContext>().UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=OnlineShopShipping;Trusted_Connection=True;TrustServerCertificate=True").Options);
}
