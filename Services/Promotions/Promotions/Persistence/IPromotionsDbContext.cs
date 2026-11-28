using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Promotions.Persistence;

internal interface IPromotionsDbContext : IReadDbContext, IWriteDbContext;
