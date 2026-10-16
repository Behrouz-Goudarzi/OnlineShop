using Microsoft.EntityFrameworkCore;

namespace OnlineShop.Shared.Seedwork.Database;

public abstract class EfDbContext(DbContextOptions options) : DbContext(options), IReadDbContext, IWriteDbContext
{
    /// <summary>
    /// Returns a read-only query for an entity with identity that is mapped by this context
    /// (aggregate roots and child entities exposed as DbSets). Owned value objects are not queryable directly.
    /// </summary>
    public IQueryable<TEntity> Query<TEntity>() where TEntity : class
    {
        //if (Model.FindEntityType(typeof(TEntity)) is null)
        //    throw new InvalidOperationException(
        //        $"'{typeof(TEntity).Name}' is not mapped by {GetType().Name}. " +
        //        "Expose it as a DbSet on this context (owned value objects are read through their owner).");

        return Set<TEntity>()
            .AsNoTracking()
            .TagWith("WITH (NOLOCK)");
    }

    DbSet<TAggregate> IWriteDbContext.Set<TAggregate>() => base.Set<TAggregate>();
}
