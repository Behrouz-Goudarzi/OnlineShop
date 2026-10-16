using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Inventory.Persistence;

internal interface IInventoryDbContext : IReadDbContext, IWriteDbContext;
