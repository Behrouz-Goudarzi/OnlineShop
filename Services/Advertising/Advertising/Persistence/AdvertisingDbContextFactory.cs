using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace OnlineShop.Services.Advertising.Persistence;

internal sealed class AdvertisingDbContextFactory : IDesignTimeDbContextFactory<AdvertisingDbContext>
{
    public AdvertisingDbContext CreateDbContext(string[] args) => new DbContextOptionsBuilder<AdvertisingDbContext>()
        .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=OnlineShopAdvertising;Trusted_Connection=True;TrustServerCertificate=True").Options is var options
        ? new AdvertisingDbContext(options) : throw new InvalidOperationException();
}
