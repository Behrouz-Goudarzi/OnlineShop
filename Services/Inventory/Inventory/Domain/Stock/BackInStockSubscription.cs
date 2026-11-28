using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;

namespace OnlineShop.Services.Inventory.Domain.Stock;

/// <summary>
/// A customer waiting for a product to come back. One row per (product, email) so a repeated click
/// does not queue the same person twice. The dispatcher notifies in batches, which is the cap that
/// stops a single restock from flooding the queue.
/// </summary>
internal sealed class BackInStockSubscription : Entity<BackInStockSubscriptionId>
{
    private BackInStockSubscription(BackInStockSubscriptionId id, CatalogProductId productId, string email,
        DateTimeOffset createdAt) : base(id)
    {
        if (productId.IsEmpty) throw new ArgumentException("A subscription needs a product.", nameof(productId));
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new ArgumentException("A subscription needs an email address.", nameof(email));
        ProductId = productId;
        Email = email.Trim().ToLowerInvariant();
        CreatedAt = createdAt;
    }

    private BackInStockSubscription() : base(default) { Email = string.Empty; }

    public CatalogProductId ProductId { get; }
    public string Email { get; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset? NotifiedAt { get; private set; }

    public bool IsPending => NotifiedAt is null;

    internal static BackInStockSubscription Create(CatalogProductId productId, string email, DateTimeOffset at) =>
        new(BackInStockSubscriptionId.New(), productId, email, at);

    internal void MarkNotified(DateTimeOffset at) => NotifiedAt = at;
}
