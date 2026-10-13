namespace OnlineShop.Shared.Seedwork.Database;

public interface IReadDbContext
{
    IQueryable<TEntity> Query<TEntity>() where TEntity : class;
}
