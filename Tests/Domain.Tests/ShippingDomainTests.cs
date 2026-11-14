using OnlineShop.Services.Shipping.Domain;
using OnlineShop.Services.Shipping.Domain.DeliverySlots;
using OnlineShop.Services.Shipping.Domain.Methods;
using OnlineShop.Services.Shipping.Domain.Zones;
using Xunit;

namespace OnlineShop.Domain.Tests;

public sealed class ShippingDomainTests
{
    [Fact]
    public void Shipping_method_fee_uses_free_threshold()
    {
        var method = ShippingMethod.Create("Courier", "COURIER", null, DeliveryType.Courier,
            50_000, 500_000, 1, 0);

        Assert.Equal(50_000, method.CalculateFee(499_999));
        Assert.Equal(0, method.CalculateFee(500_000));
        Assert.Throws<ArgumentOutOfRangeException>(() => method.CalculateFee(-1));
    }

    [Fact]
    public void Shipping_method_rejects_invalid_update_without_partial_mutation()
    {
        var method = ShippingMethod.Create("Courier", "COURIER", null, DeliveryType.Courier,
            50_000, null, 1, 0);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            method.Update("Changed", "CHANGED", null, DeliveryType.Courier, -1, null, 1, 0));

        Assert.Equal("Courier", method.Name);
        Assert.Equal("COURIER", method.Code);
        Assert.Equal(50_000, method.BaseFee);
    }

    [Fact]
    public void Shipping_zone_rejects_invalid_update_without_partial_mutation()
    {
        var zone = ShippingZone.Create("Tehran", "THR", "Tehran", "Tehran");

        Assert.Throws<ArgumentException>(() =>
            zone.Update("Changed", "CHANGED", new string('p', 121), "Tehran"));

        Assert.Equal("Tehran", zone.Name);
        Assert.Equal("THR", zone.Code);
    }

    [Fact]
    public void Delivery_slot_rejects_invalid_time_without_partial_mutation()
    {
        var slot = DeliverySlot.Create("Morning", 1, TimeSpan.FromHours(9), TimeSpan.FromHours(12), 20);

        Assert.Throws<ArgumentException>(() =>
            slot.Update("Changed", 2, TimeSpan.FromHours(12), TimeSpan.FromHours(9), 30));

        Assert.Equal("Morning", slot.Name);
        Assert.Equal(1, slot.DayOfWeek);
        Assert.Equal(TimeSpan.FromHours(9), slot.StartTime);
        Assert.Equal(20, slot.Capacity);
    }
}
