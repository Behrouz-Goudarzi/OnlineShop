namespace OnlineShop.Shared.Contracts;

/// <summary>
/// Delivery slot capacity. A reservation is atomic: it either takes a place or reports that the slot
/// is full, and it is released when the order is cancelled or its payment reservation expires.
/// </summary>
public interface IShippingSlotReserver
{
    Task<bool> ReserveAsync(Guid slotId, DateOnly date, CancellationToken cancellationToken = default);

    Task ReleaseAsync(Guid slotId, DateOnly date, CancellationToken cancellationToken = default);

    Task<int> RemainingAsync(Guid slotId, DateOnly date, CancellationToken cancellationToken = default);
}
