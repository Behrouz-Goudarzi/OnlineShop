using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Content.Persistence;

internal interface IContentDbContext : IReadDbContext, IWriteDbContext;
