using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace OnlineShop.Services.Promotions.Persistence;

/// <summary>
/// Lets <c>dotnet ef</c> build the model without the API host's secrets. The connection string is
/// only used to generate SQL; no database is contacted by <c>migrations add</c>.
/// </summary>
internal sealed class PromotionsDbContextFactory : IDesignTimeDbContextFactory<PromotionsDbContext>
{
    public PromotionsDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<PromotionsDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=OnlineShop_DesignTime;Trusted_Connection=True;")
            .Options);
}
