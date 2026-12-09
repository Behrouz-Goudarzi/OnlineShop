using System.Net;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

/// <summary>
/// §13.6 (D-15, D-21): the same <c>Idempotency-Key</c> with the same request returns the original
/// result, and the same key with a different request is refused — answering with the first order
/// would hand the client something it never asked for.
/// </summary>
[Collection(IntegrationCollection.Name)]
public sealed class IdempotencyTests
{
    private readonly ApiFixture _fixture;

    public IdempotencyTests(ApiFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task The_same_key_and_body_return_the_same_order_once()
    {
        var customer = await TestData.RegisterCustomerAsync(_fixture);
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse, location,
            1_000_000, stock: 10);
        var delivery = await TestData.CreateDeliveryAsync(_fixture.BackOffice, "تهران");
        var key = Guid.NewGuid().ToString("N");

        var first = await TestData.PlaceOrderAsync(customer, product, 1, delivery.ZoneId, delivery.MethodId,
            idempotencyKey: key);
        await first.Response.ExpectAsync(HttpStatusCode.Created, "place the order");

        var second = await TestData.PlaceOrderAsync(customer, product, 1, delivery.ZoneId, delivery.MethodId,
            idempotencyKey: key);
        await second.Response.ExpectAsync(HttpStatusCode.Created, "replay the order");
        Assert.Equal(first.OrderId, second.OrderId);
        var firstBody = await first.Response.JsonAsync();
        var secondBody = await second.Response.JsonAsync();
        var orderNumber = firstBody.GetProperty("orderNumber").GetString();
        Assert.Matches("^ORD-[0-9]+$", orderNumber!);
        Assert.Equal(orderNumber, secondBody.GetProperty("orderNumber").GetString());

        var detailResponse = await customer.GetAsync($"/api/orders/{first.OrderId}");
        await detailResponse.ExpectAsync(HttpStatusCode.OK, "read the order number in details");
        Assert.Equal(orderNumber, (await detailResponse.JsonAsync()).GetProperty("orderNumber").GetString());

        var listResponse = await _fixture.BackOffice.GetAsync($"/api/orders?q={Uri.EscapeDataString(orderNumber!)}");
        await listResponse.ExpectAsync(HttpStatusCode.OK, "search by the customer-facing order number");
        var searchResults = await listResponse.JsonAsync();
        Assert.Equal(1, searchResults.GetProperty("totalCount").GetInt32());
        Assert.Equal(orderNumber, searchResults.GetProperty("items")[0].GetProperty("orderNumber").GetString());

        var orders = await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Orders].[Orders] WHERE [IdempotencyKey] = @key", ("@key", key));
        Assert.Equal(1L, orders);
        // The replay must not hold a second unit.
        Assert.Equal(1m, await Sql.ReservedAsync(product));
    }

    [Fact]
    public async Task The_same_key_with_a_different_body_is_refused()
    {
        var customer = await TestData.RegisterCustomerAsync(_fixture);
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse, location,
            1_000_000, stock: 10);
        var other = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse, location,
            2_000_000, stock: 10);
        var delivery = await TestData.CreateDeliveryAsync(_fixture.BackOffice, "تهران");
        var key = Guid.NewGuid().ToString("N");

        var first = await TestData.PlaceOrderAsync(customer, product, 1, delivery.ZoneId, delivery.MethodId,
            idempotencyKey: key);
        await first.Response.ExpectAsync(HttpStatusCode.Created, "place the order");

        // A different basket, the same key: this is a client bug and must be visible as one.
        var edited = await TestData.PlaceOrderAsync(customer, other, 3, delivery.ZoneId, delivery.MethodId,
            idempotencyKey: key);
        Assert.Equal(HttpStatusCode.Conflict, edited.Response.StatusCode);
        Assert.Equal("idempotency.key_reused", await edited.Response.ProblemCodeAsync());

        // And the original order is untouched.
        var stored = await customer.GetAsync($"/api/orders/{first.OrderId}");
        await stored.ExpectAsync(HttpStatusCode.OK, "the original order is still readable");
        var body = await stored.JsonAsync();
        Assert.Equal(1, body.GetProperty("lineCount").GetInt32());
    }

    [Fact]
    public async Task An_order_without_a_key_is_refused()
    {
        var customer = await TestData.RegisterCustomerAsync(_fixture);
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse, location,
            1_000_000, stock: 10);
        var delivery = await TestData.CreateDeliveryAsync(_fixture.BackOffice, "تهران");

        var response = await customer.PostJsonAsync("/api/orders", new
        {
            customerName = "مشتری",
            lines = new[] { new { productId = product, quantity = 1m } },
            confirm = true,
            shippingMethodId = delivery.MethodId,
            shippingZoneId = delivery.ZoneId,
            city = "تهران"
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Two_orders_with_the_same_key_and_body_do_not_hold_two_units()
    {
        var customer = await TestData.RegisterCustomerAsync(_fixture);
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        // The shelf is deliberately one unit short of the number of duplicates: the loser of the key
        // race must still get the order the key already created instead of an "out of stock" refusal.
        var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse, location,
            1_000_000, stock: 5);
        var delivery = await TestData.CreateDeliveryAsync(_fixture.BackOffice, "تهران");
        var key = Guid.NewGuid().ToString("N");

        var attempts = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ =>
            TestData.PlaceOrderAsync(customer, product, 1, delivery.ZoneId, delivery.MethodId,
                idempotencyKey: key)));

        // Every duplicate must be answered with the one order the key created, whatever else the
        // shop was doing at the time (here: the shelf is one unit short of the number of duplicates).
        foreach (var attempt in attempts.Where(attempt => attempt.Response.StatusCode != HttpStatusCode.Created))
            Assert.Fail($"a duplicate of the key must return the created order, got " +
                        $"{(int)attempt.Response.StatusCode} {attempt.Response.StatusCode}: " +
                        await attempt.Response.Content.ReadAsStringAsync());
        Assert.Single(attempts.Select(attempt => attempt.OrderId).Distinct());
        Assert.Equal(1m, await Sql.ReservedAsync(product));
    }
}
