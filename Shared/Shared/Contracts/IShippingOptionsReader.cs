namespace OnlineShop.Shared.Contracts;

/// <summary>One shipping method the customer can pick, with the fee already calculated for the cart.</summary>
public sealed record ShippingMethodOption(Guid Id, string Name, decimal Fee);

/// <summary>One delivery slot on one date, with the places still free.</summary>
public sealed record DeliverySlotOption(Guid Id, string Name, DateOnly Date, int Remaining);

/// <summary>Everything checkout needs to offer delivery for a city.</summary>
public sealed record ShippingOptionsSnapshot(Guid? ZoneId, string? ZoneName, string? ZoneCode,
    IReadOnlyList<ShippingMethodOption> Methods, IReadOnlyList<DeliverySlotOption> Slots);

/// <summary>
/// The storefront's delivery options for one city and cart value. A city outside every zone returns
/// <c>null</c>, which checkout turns into <c>shipping.out_of_area</c>.
/// </summary>
public interface IShippingOptionsReader
{
    Task<ShippingOptionsSnapshot?> GetForCityAsync(string city, decimal subtotal, int daysAhead = 7,
        CancellationToken cancellationToken = default);
}
