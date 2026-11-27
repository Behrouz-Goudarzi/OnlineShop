using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Audit.Persistence;

internal interface IAuditDbContext : IReadDbContext, IWriteDbContext;
