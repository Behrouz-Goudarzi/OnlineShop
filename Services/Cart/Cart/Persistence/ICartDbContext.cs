using OnlineShop.Shared.Seedwork.Database;
namespace OnlineShop.Services.Cart.Persistence;
internal interface ICartDbContext : IReadDbContext, IWriteDbContext;
