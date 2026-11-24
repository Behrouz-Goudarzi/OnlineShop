namespace OnlineShop.Services.Shipping.Domain.Zones;

/// <summary>
/// Which shipping methods a zone actually serves. A method that is not listed here cannot be
/// quoted or chosen for that zone.
/// </summary>
internal sealed class ShippingZoneMethod
{
    private ShippingZoneMethod() { }

    internal ShippingZoneMethod(Guid zoneId, Guid methodId)
    {
        ZoneId = zoneId;
        MethodId = methodId;
    }

    public Guid ZoneId { get; private set; }
    public Guid MethodId { get; private set; }
}
