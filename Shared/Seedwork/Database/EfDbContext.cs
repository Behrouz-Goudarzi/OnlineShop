using Microsoft.EntityFrameworkCore;

namespace OnlineShop.Shared.Seedwork.Database;

public abstract class EfDbContext(DbContextOptions options) : DbContext(options), IReadDbContext, IWriteDbContext
{
    /// <summary>
    /// Returns a read-only query. TagWith is intentionally explicit; it produces a SQL comment
    /// and must not be mistaken for a provider-independent NOLOCK hint.
    /// </summary>
    public IQueryable<TEntity> Query<TEntity>() where TEntity : class =>
        Set<TEntity>()
            .AsNoTracking()
            .TagWith("WITH (NOLOCK)");

    DbSet<TAggregate> IWriteDbContext.Set<TAggregate>() => base.Set<TAggregate>();
}
