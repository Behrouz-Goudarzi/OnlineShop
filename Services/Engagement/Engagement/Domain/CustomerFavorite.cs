using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Engagement.Domain.StronglyTypeds;
namespace OnlineShop.Services.Engagement.Domain;

internal sealed class CustomerFavorite : AggregateRoot<FavoriteId>
{
    private CustomerFavorite() : base(default) { }
    private CustomerFavorite(FavoriteId id, CustomerId userId, CatalogProductId productId) : base(id) { UserId = userId; ProductId = productId; CreatedAt = DateTimeOffset.UtcNow; }
    public CustomerId UserId { get; private set; }
    public CatalogProductId ProductId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public static CustomerFavorite Create(CustomerId userId, CatalogProductId productId) => new(FavoriteId.New(), userId, productId);
}
