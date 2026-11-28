using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace OnlineShop.Services.Loyalty.Persistence;

/// <summary>
/// Lets <c>dotnet ef</c> build the model without the API host's secrets. The connection string is
/// only used to generate SQL; no database is contacted by <c>migrations add</c>.
/// </summary>
internal sealed class LoyaltyDbContextFactory : IDesignTimeDbContextFactory<LoyaltyDbContext>
{
    public LoyaltyDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<LoyaltyDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=OnlineShop_DesignTime;Trusted_Connection=True;")
            .Options);
}
