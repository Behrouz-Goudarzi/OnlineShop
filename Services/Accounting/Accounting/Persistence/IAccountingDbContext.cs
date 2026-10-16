using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Accounting.Persistence;

internal interface IAccountingDbContext : IReadDbContext, IWriteDbContext;
