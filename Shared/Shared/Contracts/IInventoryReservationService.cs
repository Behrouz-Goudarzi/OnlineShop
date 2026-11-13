namespace OnlineShop.Shared.Contracts;

public sealed record InventoryReservationLine(Guid ProductId, decimal Quantity);
public sealed record InventoryReservationRequest(Guid OrderId, string IdempotencyKey,
    IReadOnlyCollection<InventoryReservationLine> Lines, DateTimeOffset ExpiresAt);
public sealed record InventoryReservationResult(bool Succeeded, Guid OrderId, string? FailureReason = null);

public interface IInventoryReservationService
{
    Task<InventoryReservationResult> ReserveAsync(InventoryReservationRequest request, CancellationToken cancellationToken = default);
    Task ReleaseAsync(Guid orderId, string reason, CancellationToken cancellationToken = default);
    Task ConsumeAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<int> ReleaseExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken = default);
}
