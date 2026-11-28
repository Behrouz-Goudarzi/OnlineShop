using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Returns.Persistence;

internal interface IReturnsDbContext : IReadDbContext, IWriteDbContext;
