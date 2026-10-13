namespace OnlineShop.Shared.Seedwork;

public interface IDomainEvent
{
    DateTimeOffset OccurredOn { get; }
}
