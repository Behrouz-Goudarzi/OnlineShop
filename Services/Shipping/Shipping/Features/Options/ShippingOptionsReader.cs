using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Shipping.Domain.DeliverySlots;
using OnlineShop.Services.Shipping.Domain.Methods;
using OnlineShop.Services.Shipping.Domain.Zones;
using OnlineShop.Services.Shipping.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Shipping.Features.Options;

/// <summary>
/// آ§8: the zone that serves a city, the methods allowed in that zone, and the slots with the places
/// still free. A city that no active zone serves returns <c>null</c> so checkout can refuse it.
/// </summary>
internal sealed class ShippingOptionsReader(IShippingDbContext db) : IShippingOptionsReader
{
    public async Task<ShippingOptionsSnapshot?> GetForCityAsync(string city, decimal subtotal, int daysAhead = 7,
        CancellationToken cancellationToken = default)
    {
        var normalized = Normalize(city);
        if (normalized.Length == 0) return null;

        var zones = await db.Query<ShippingZone>().Where(zone => zone.Active).ToListAsync(cancellationToken);
        var zone = zones.FirstOrDefault(item => Normalize(item.City) == normalized)
                   ?? zones.FirstOrDefault(item => item.City is null);
        if (zone is null) return null;

        var methodIds = await db.Query<ShippingZoneMethod>()
            .Where(link => link.ZoneId == zone.Id)
            .Select(link => link.MethodId)
            .ToListAsync(cancellationToken);
        var methods = await db.Query<ShippingMethod>()
            .Where(method => method.Active && methodIds.Contains(method.Id))
            .ToListAsync(cancellationToken);
        var options = methods
            .Select(method => new ShippingMethodOption(method.Id, method.Name, method.CalculateFee(subtotal)))
            .OrderBy(option => option.Fee)
            .ToList();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var from = today.AddDays(1);
        var to = today.AddDays(Math.Clamp(daysAhead, 1, 30));
        var requestedWeekDays = Enumerable.Range(0, to.DayNumber - from.DayNumber + 1)
            .Select(offset => (int)from.AddDays(offset).DayOfWeek)
            .Distinct()
            .ToArray();
        var slots = await db.Query<DeliverySlot>()
            .Where(slot => slot.Active && (slot.DayOfWeek == null || requestedWeekDays.Contains(slot.DayOfWeek.Value)))
            .ToListAsync(cancellationToken);

        var loads = await db.Query<DeliverySlotLoad>()
            .Where(load => load.Date >= from && load.Date <= to)
            .ToListAsync(cancellationToken);

        var slotOptions = new List<DeliverySlotOption>();
        foreach (var slot in slots)
        {
            for (var date = from; date <= to; date = date.AddDays(1))
            {
                if (slot.DayOfWeek is { } day && (int)date.DayOfWeek != day) continue;
                var load = loads.FirstOrDefault(item => item.SlotId == slot.Id && item.Date == date);
                var remaining = load is null ? slot.Capacity : Math.Max(0, load.Capacity - load.Reserved);
                if (remaining <= 0) continue;
                slotOptions.Add(new DeliverySlotOption(slot.Id, slot.Name, date, remaining));
            }
        }

        return new ShippingOptionsSnapshot(zone.Id, zone.Name, zone.Code, options,
            slotOptions.OrderBy(option => option.Date).ThenBy(option => option.Name).ToList());
    }

    private static string Normalize(string? value) =>
        (value ?? string.Empty).Trim().Replace('\u064A', '\u06CC').Replace('\u0643', '\u06A9').Replace("\u200C", string.Empty);
}
