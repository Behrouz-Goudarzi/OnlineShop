namespace OnlineShop.Shared.Contracts;

public sealed record CatalogProductSnapshot(Guid ProductId, string Name, decimal UnitPrice, decimal MinimumQuantity, decimal Increment, decimal MaximumQuantity, bool ByWeight);

public interface IProductSnapshotReader
{
    Task<CatalogProductSnapshot?> GetAsync(Guid productId, CancellationToken cancellationToken = default);
}
