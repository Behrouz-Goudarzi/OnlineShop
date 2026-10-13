namespace OnlineShop.Shared.Seedwork;

public abstract class AggregateRoot<TKey> : Entity<TKey> where TKey : notnull
{
    protected AggregateRoot(TKey id) : base(id) { }
}
