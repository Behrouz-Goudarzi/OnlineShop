using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Shipping.Persistence;

internal interface IShippingDbContext : IReadDbContext, IWriteDbContext;
