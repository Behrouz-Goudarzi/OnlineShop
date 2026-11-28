using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Shipping.Domain.DeliverySlots;

/// <summary>
/// How much of one delivery slot is taken on one date. The row is the concurrency guard: a reservation
/// is an <c>UPDATE … SET Reserved = Reserved + 1 WHERE Reserved &lt; Capacity</c> whose affected-row count
/// decides the outcome, so two checkouts can never take the last place twice.
/// </summary>
internal sealed class DeliverySlotLoad
{
    private DeliverySlotLoad() { }

    public Guid SlotId { get; private set; }
    public DateOnly Date { get; private set; }
    public int Capacity { get; private set; }
    public int Reserved { get; private set; }

    public static DeliverySlotLoad Create(Guid slotId, DateOnly date, int capacity) =>
        new() { SlotId = slotId, Date = date, Capacity = capacity, Reserved = 1 };

    public int Remaining => Math.Max(0, Capacity - Reserved);

    public void Take() => Reserved += 1;
    public void Release() => Reserved = Math.Max(0, Reserved - 1);

    /// <summary>The slot capacity may be edited later; the row keeps the newest value for future takes.</summary>
    public void SyncCapacity(int capacity) => Capacity = capacity;
}
