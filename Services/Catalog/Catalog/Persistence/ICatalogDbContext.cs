using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Persistence;

internal interface ICatalogDbContext : IReadDbContext, IWriteDbContext;
