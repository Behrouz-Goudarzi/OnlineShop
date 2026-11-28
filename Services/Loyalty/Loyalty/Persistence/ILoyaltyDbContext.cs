using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Loyalty.Persistence;

internal interface ILoyaltyDbContext : IReadDbContext, IWriteDbContext;
