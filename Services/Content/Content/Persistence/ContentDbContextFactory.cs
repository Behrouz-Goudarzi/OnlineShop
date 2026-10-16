using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace OnlineShop.Services.Content.Persistence;

internal sealed class ContentDbContextFactory : IDesignTimeDbContextFactory<ContentDbContext>
{
    public ContentDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ContentDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=OnlineShopContent;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        return new ContentDbContext(options);
    }
}
