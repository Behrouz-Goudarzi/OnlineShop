using Microsoft.EntityFrameworkCore;

namespace OnlineShop.Shared.Seedwork.Database;

public interface IWriteDbContext : IUnitOfWork
{
    DbSet<TAggregate> Set<TAggregate>() where TAggregate : class;
}
