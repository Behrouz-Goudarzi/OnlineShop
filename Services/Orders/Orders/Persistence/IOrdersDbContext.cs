using OnlineShop.Shared.Seedwork.Database;
namespace OnlineShop.Services.Orders.Persistence;
internal interface IOrdersDbContext : IReadDbContext, IWriteDbContext
{
    Task<string?> GetStoredCurrencyCodeAsync(Guid orderId, CancellationToken cancellationToken);
}
