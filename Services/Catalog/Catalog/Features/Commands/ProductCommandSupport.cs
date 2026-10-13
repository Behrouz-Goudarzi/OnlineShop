using Microsoft.EntityFrameworkCore;
using OnlineShop.Shared.Seedwork.Database;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;

namespace OnlineShop.Services.Catalog.Features.Commands;

internal static class ProductCommandSupport
{
    internal static async Task<Product> GetProductAsync(IWriteDbContext db, Guid id, CancellationToken cancellationToken)
    {
        var product = await db.Set<Product>().FirstOrDefaultAsync(item => item.Id == new ProductId(id), cancellationToken);
        return product ?? throw new KeyNotFoundException("Product was not found.");
    }
}
