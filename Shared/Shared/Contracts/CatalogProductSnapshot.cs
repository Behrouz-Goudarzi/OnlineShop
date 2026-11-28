namespace OnlineShop.Shared.Contracts;

public sealed record CatalogProductSnapshot(Guid ProductId, string Name, decimal UnitPrice, decimal MinimumQuantity, decimal Increment, decimal MaximumQuantity, bool ByWeight, IReadOnlyList<CatalogQuantityDiscountTier>? DiscountTiers = null,
    /// <summary>D-06: food, perishable, hygiene and personalised goods are not returnable for a change of mind.</summary>
    bool NonReturnable = false);

public sealed record CatalogQuantityDiscountTier(decimal MinimumQuantity, decimal Percentage);

public interface IProductSnapshotReader
{
    Task<CatalogProductSnapshot?> GetAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CatalogProductSnapshot>> GetManyAsync(IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken = default);
}

public interface IShippingQuoteReader
{
    Task<decimal?> GetFeeAsync(decimal subtotal, Guid zoneId, Guid methodId, Guid? deliverySlotId = null,
        CancellationToken cancellationToken = default);
}
