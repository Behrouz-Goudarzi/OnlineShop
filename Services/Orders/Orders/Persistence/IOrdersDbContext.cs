using OnlineShop.Shared.Seedwork.Database;
namespace OnlineShop.Services.Orders.Persistence;
internal interface IOrdersDbContext : IReadDbContext, IWriteDbContext;
