namespace OnlineShop.Shared.Contracts;

public sealed record CatalogProductSnapshot(Guid ProductId, string Name, decimal UnitPrice, decimal MinimumQuantity, decimal Increment, decimal MaximumQuantity, bool ByWeight, IReadOnlyList<CatalogQuantityDiscountTier>? DiscountTiers = null);

public sealed record CatalogQuantityDiscountTier(decimal MinimumQuantity, decimal Percentage);

public interface IProductSnapshotReader
{
    Task<CatalogProductSnapshot?> GetAsync(Guid productId, CancellationToken cancellationToken = default);
}
