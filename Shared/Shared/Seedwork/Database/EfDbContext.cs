using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace OnlineShop.Shared.Seedwork.Database;

public abstract class EfDbContext(DbContextOptions options) : DbContext(options), IReadDbContext, IWriteDbContext
{
    private static IReadOnlyList<IDomainEvent> CollectDomainEvents(ChangeTracker changeTracker) =>
        changeTracker.Entries()
            .Select(entry => entry.Entity)
            .OfType<IHasDomainEvents>()
            .SelectMany(entity => entity.DomainEvents)
            .ToArray();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        var events = CollectDomainEvents(ChangeTracker);
        var result = base.SaveChanges(acceptAllChangesOnSuccess);
        ClearAndDispatch(events).GetAwaiter().GetResult();
        return result;
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var events = CollectDomainEvents(ChangeTracker);
        var result = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        await ClearAndDispatch(events, cancellationToken);
        return result;
    }

    private async Task ClearAndDispatch(IReadOnlyList<IDomainEvent> events, CancellationToken cancellationToken = default)
    {
        foreach (var entity in ChangeTracker.Entries().Select(entry => entry.Entity).OfType<IHasDomainEvents>())
            entity.ClearDomainEvents();

        var dispatcher = this.GetService<IDomainEventDispatcher>();
        if (dispatcher is not null)
            await dispatcher.DispatchAsync(events, cancellationToken);
    }

    /// <summary>
    /// Returns a read-only query for an entity with identity that is mapped by this context
    /// (aggregate roots and child entities exposed as DbSets). Owned value objects are not queryable directly.
    /// </summary>
    public IQueryable<TEntity> Query<TEntity>() where TEntity : class
    {
        return Set<TEntity>()
            .AsNoTracking()
            .TagWith("WITH (NOLOCK)");
    }

    DbSet<TAggregate> IWriteDbContext.Set<TAggregate>() => base.Set<TAggregate>();
}
