namespace OnlineShop.Shared.Contracts;

/// <summary>Inventory-owned, idempotent restocking for a partial order cancellation.</summary>
public interface ICancellationRestockService
{
    Task<CancellationRestockResult> RegisterAsync(Guid operationId, IReadOnlyCollection<RestockLine> lines,
        string reason, CancellationToken cancellationToken = default);
}

public enum CancellationRestockStatus
{
    Registered,
    OperationConflict,
    MissingLocation
}

public sealed record CancellationRestockLine(Guid ProductId, decimal Quantity);

public sealed record CancellationRestockResult(CancellationRestockStatus Status,
    IReadOnlyList<CancellationRestockLine> Lines)
{
    public bool Succeeded => Status == CancellationRestockStatus.Registered;
}
