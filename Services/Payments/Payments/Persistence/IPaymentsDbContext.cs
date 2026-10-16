using OnlineShop.Shared.Seedwork.Database;
namespace OnlineShop.Services.Payments.Persistence;
internal interface IPaymentsDbContext : IReadDbContext, IWriteDbContext;
