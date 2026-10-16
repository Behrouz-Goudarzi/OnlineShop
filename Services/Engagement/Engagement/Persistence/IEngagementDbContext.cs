using OnlineShop.Shared.Seedwork.Database;
namespace OnlineShop.Services.Engagement.Persistence;
internal interface IEngagementDbContext : IReadDbContext, IWriteDbContext;
