using System.Net;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

/// <summary>
/// §13.5: a delivery window has a fixed number of places and a checkout takes one with a conditional
/// update, so a slot that fills up mid-checkout refuses the next order with 409 instead of
/// overbooking the courier (§8).
/// </summary>
[Collection(IntegrationCollection.Name)]
public sealed class ParallelSlotCapacityTests
{
    private const int Capacity = 2;
    private const int Buyers = 12;
    private const int Repetitions = 3;

    private readonly ApiFixture _fixture;

    public ParallelSlotCapacityTests(ApiFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task A_delivery_slot_is_never_overbooked()
    {
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        var delivery = await TestData.CreateDeliveryAsync(_fixture.BackOffice, "تهران");
        var buyers = new List<Session>();
        for (var i = 0; i < Buyers; i++)
            buyers.Add(await TestData.RegisterCustomerAsync(_fixture));
        var date = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2));

        for (var run = 1; run <= Repetitions; run++)
        {
            var slot = await TestData.CreateSlotAsync(_fixture.BackOffice, Capacity);
            var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse,
                location, 1_000_000, stock: Buyers * 2);

            var attempts = buyers.Select(buyer => PlaceWithSlotAsync(buyer, product, delivery.ZoneId,
                delivery.MethodId, slot, date)).ToArray();
            var results = await Task.WhenAll(attempts);

            var accepted = results.Count(result => result.StatusCode == HttpStatusCode.Created);
            // A bare "expected 2, got 1" hides whether the rest were refused with the right 409 or
            // failed some other way, so the failure carries every response the server produced.
            Assert.True(accepted == Capacity,
                $"run {run}: expected exactly {Capacity} accepted of {Buyers}, got {accepted}. " +
                await ExplainAsync(results));
            Assert.All(results.Where(result => result.StatusCode != HttpStatusCode.Created),
                result => Assert.Equal(HttpStatusCode.Conflict, result.StatusCode));

            var load = await Sql.ScalarAsync(
                "SELECT [Reserved] FROM [Shipping].[DeliverySlotLoads] WHERE [SlotId] = @slot AND [Date] = @date",
                ("@slot", slot), ("@date", date.ToDateTime(TimeOnly.MinValue)));
            var capacity = await Sql.ScalarAsync(
                "SELECT [Capacity] FROM [Shipping].[DeliverySlotLoads] WHERE [SlotId] = @slot AND [Date] = @date",
                ("@slot", slot), ("@date", date.ToDateTime(TimeOnly.MinValue)));
            Assert.Equal(Capacity, load);
            Assert.True(load <= capacity, $"run {run}: {load} places taken in a slot of {capacity}");
        }
    }

    private static async Task<HttpResponseMessage> PlaceWithSlotAsync(Session buyer, Guid product, Guid zoneId,
        Guid methodId, Guid slotId, DateOnly date)
    {
        var response = await buyer.PostJsonAsync("/api/orders", new
        {
            customerName = "مشتری",
            lines = new[] { new { productId = product, quantity = 1m } },
            confirm = true,
            shippingMethodId = methodId,
            shippingZoneId = zoneId,
            deliverySlotId = slotId,
            deliveryDate = date,
            shippingFee = 0,
            city = "تهران"
        }, Guid.NewGuid().ToString("N"));
        return response;
    }

    private static async Task<string> ExplainAsync(IEnumerable<HttpResponseMessage> responses)
    {
        var parts = new List<string>();
        foreach (var response in responses)
        {
            var body = await response.Content.ReadAsStringAsync();
            if (body.Length > 400) body = body[..400];
            parts.Add($"{(int)response.StatusCode} {response.StatusCode}: {body}");
        }

        return string.Join(" | ", parts);
    }
}
