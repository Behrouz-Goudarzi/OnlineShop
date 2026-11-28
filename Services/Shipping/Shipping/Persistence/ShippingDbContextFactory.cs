using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace OnlineShop.Services.Shipping.Persistence;

/// <summary>
/// Lets <c>dotnet ef</c> build the model without the API host's secrets. The connection string is
/// only used to generate SQL; no database is contacted by <c>migrations add</c>.
/// </summary>
internal sealed class ShippingDbContextFactory : IDesignTimeDbContextFactory<ShippingDbContext>
{
    public ShippingDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<ShippingDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=OnlineShop_DesignTime;Trusted_Connection=True;")
            .Options);
}
