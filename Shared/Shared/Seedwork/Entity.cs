namespace OnlineShop.Shared.Seedwork;

public interface IHasDomainEvents
{
    IReadOnlyCollection<IDomainEvent> DomainEvents { get; }
    void ClearDomainEvents();
}

public abstract class Entity<TKey> : IHasDomainEvents where TKey : notnull
{
    private readonly List<IDomainEvent> _domainEvents = [];

    protected Entity(TKey id) => Id = id;

    public TKey Id { get; protected init; }
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void AddDomainEvent(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);
    public void ClearDomainEvents() => _domainEvents.Clear();

    public override bool Equals(object? obj) => obj is Entity<TKey> other && EqualityComparer<TKey>.Default.Equals(Id, other.Id);
    public override int GetHashCode() => EqualityComparer<TKey>.Default.GetHashCode(Id);
}
