using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.DeliverySlots;
using OnlineShop.Services.Shipping.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Shipping.Features.DeliverySlots.Capacity;

/// <summary>
/// §8 delivery slot capacity. The take is a conditional update, never a read-then-write: the row is
/// only incremented while it still has room, and the affected-row count is the answer.
/// </summary>
internal sealed class SlotCapacityService(IShippingDbContext db) : IShippingSlotReserver
{
    public async Task<bool> ReserveAsync(Guid slotId, DateOnly date, CancellationToken cancellationToken = default)
    {
        if (slotId == Guid.Empty) return false;

        for (var attempt = 0; attempt < 3; attempt++)
        {
            var slot = await db.Query<DeliverySlot>()
                .FirstOrDefaultAsync(item => item.Id == slotId && item.Active, cancellationToken);
            if (slot is null || !slot.AppliesTo(null, null)) return false;

            var taken = await db.Set<DeliverySlotLoad>()
                .Where(load => load.SlotId == slotId && load.Date == date && load.Reserved < load.Capacity)
                .ExecuteUpdateAsync(setters => setters
                        .SetProperty(load => load.Reserved, load => load.Reserved + 1)
                        .SetProperty(load => load.Capacity, slot.Capacity),
                    cancellationToken);
            if (taken > 0) return true;

            var exists = await db.Query<DeliverySlotLoad>()
                .AnyAsync(load => load.SlotId == slotId && load.Date == date, cancellationToken);
            if (exists) return false;

            // No row yet: create it with the first place taken. A parallel insert loses the unique
            // index and retries, which then takes the conditional update path above.
            db.Set<DeliverySlotLoad>().Add(DeliverySlotLoad.Create(slotId, date, slot.Capacity));
            try
            {
                await db.SaveChangesAsync(cancellationToken);
                return true;
            }
            catch (DbUpdateException)
            {
                // A parallel insert won the unique key; the next attempt takes the update path.
                var local = db.Set<DeliverySlotLoad>().Local.FirstOrDefault();
                if (local is not null) db.Set<DeliverySlotLoad>().Local.Remove(local);
            }
        }

        return false;
    }

    public async Task ReleaseAsync(Guid slotId, DateOnly date, CancellationToken cancellationToken = default)
    {
        if (slotId == Guid.Empty) return;
        await db.Set<DeliverySlotLoad>()
            .Where(load => load.SlotId == slotId && load.Date == date && load.Reserved > 0)
            .ExecuteUpdateAsync(setters => setters.SetProperty(load => load.Reserved, load => load.Reserved - 1),
                cancellationToken);
    }

    public async Task<int> RemainingAsync(Guid slotId, DateOnly date, CancellationToken cancellationToken = default)
    {
        var slot = await db.Query<DeliverySlot>()
            .FirstOrDefaultAsync(item => item.Id == slotId && item.Active, cancellationToken);
        if (slot is null) return 0;
        var load = await db.Query<DeliverySlotLoad>()
            .FirstOrDefaultAsync(item => item.SlotId == slotId && item.Date == date, cancellationToken);
        return load is null ? slot.Capacity : Math.Max(0, load.Capacity - load.Reserved);
    }
}
