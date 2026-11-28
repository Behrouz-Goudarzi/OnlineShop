using System.Net;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

/// <summary>
/// §13.4: the client never sends a price the shop trusts. Every number the customer sees comes from
/// the same server-side engine, so the quote, the order and the stored total cannot disagree (D-01,
/// D-11).
/// </summary>
[Collection(IntegrationCollection.Name)]
public sealed class PricingQuoteTests
{
    private readonly ApiFixture _fixture;

    public PricingQuoteTests(ApiFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task The_quote_uses_the_catalog_price_and_not_the_one_in_the_body()
    {
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        const decimal price = 1_850_000;
        var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse, location,
            price, 100);

        var quote = await _fixture.Anonymous.PostJsonAsync("/api/cart/quote", new
        {
            items = new[] { new { productId = product, quantity = 2m, unitPrice = 1m, price = 1m } }
        });
        await quote.ExpectAsync(HttpStatusCode.OK, "quote a basket with an injected price");
        var body = await quote.JsonAsync();

        var line = body.GetProperty("lines")[0];
        Assert.Equal(price, line.GetProperty("unitPrice").GetDecimal());
        Assert.Equal(price * 2, line.GetProperty("gross").GetDecimal());
        Assert.Equal(price * 2, body.GetProperty("total").GetDecimal());
    }

    [Fact]
    public async Task A_changed_catalog_price_moves_the_quote_and_warns_the_customer()
    {
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        const decimal original = 1_000_000;
        var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse, location,
            original, 100);

        var unchanged = await _fixture.Anonymous.PostJsonAsync("/api/cart/quote", new
        {
            items = new[] { new { productId = product, quantity = 1m, expectedUnitPrice = original } }
        });
        var unchangedBody = await unchanged.JsonAsync();
        Assert.False(unchangedBody.GetProperty("lines")[0].GetProperty("priceChanged").GetBoolean());

        var reprice = await _fixture.BackOffice.PatchJsonAsync($"/api/catalog/products/{product}/price",
            new { price = original + 250_000, reason = "تست" });
        await reprice.ExpectAsync(HttpStatusCode.OK, "change the catalog price");

        var changed = await _fixture.Anonymous.PostJsonAsync("/api/cart/quote", new
        {
            items = new[] { new { productId = product, quantity = 1m, expectedUnitPrice = original } }
        });
        await changed.ExpectAsync(HttpStatusCode.OK, "re-quote after a price change");
        var changedBody = await changed.JsonAsync();
        Assert.True(changedBody.GetProperty("lines")[0].GetProperty("priceChanged").GetBoolean());
        Assert.Equal(original + 250_000, changedBody.GetProperty("total").GetDecimal());
        Assert.NotEmpty(changedBody.GetProperty("warnings").EnumerateArray());
    }

    [Fact]
    public async Task The_stored_order_total_equals_the_quote_the_customer_saw()
    {
        var customer = await TestData.RegisterCustomerAsync(_fixture);
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        const decimal price = 3_100_000;
        var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse, location,
            price, 100);
        var delivery = await TestData.CreateDeliveryAsync(_fixture.BackOffice, "تهران");

        var quote = await customer.PostJsonAsync("/api/cart/quote", new
        {
            items = new[] { new { productId = product, quantity = 3m } }
        });
        await quote.ExpectAsync(HttpStatusCode.OK, "quote before ordering");
        var quotedTotal = (await quote.JsonAsync()).GetProperty("total").GetDecimal();

        var (placed, orderId) = await TestData.PlaceOrderAsync(customer, product, 3, delivery.ZoneId,
            delivery.MethodId);
        await placed.ExpectAsync(HttpStatusCode.Created, "place the quoted order");
        var placedTotal = (await placed.JsonAsync()).GetProperty("total").GetDecimal();
        Assert.Equal(quotedTotal, placedTotal);

        var stored = await customer.GetAsync($"/api/orders/{orderId}");
        Assert.Equal(quotedTotal, (await stored.JsonAsync()).GetProperty("total").GetDecimal());
    }

    [Fact]
    public async Task A_quantity_below_the_minimum_is_refused()
    {
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        // A weighed product sold in 100 g steps with a 250 g minimum.
        var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse, location,
            500_000, 10_000, salesUnit: "Gram", minimum: 250, increment: 100);

        var tooSmall = await _fixture.Anonymous.PostJsonAsync("/api/cart/quote", new
        {
            items = new[] { new { productId = product, quantity = 10m } }
        });
        Assert.False(tooSmall.IsSuccessStatusCode,
            $"a quantity under the minimum must be refused, got {(int)tooSmall.StatusCode}");

        var offGrid = await _fixture.Anonymous.PostJsonAsync("/api/cart/quote", new
        {
            items = new[] { new { productId = product, quantity = 275m } }
        });
        Assert.False(offGrid.IsSuccessStatusCode,
            $"a quantity that is not a multiple of the step must be refused, got {(int)offGrid.StatusCode}");

        var negative = await _fixture.Anonymous.PostJsonAsync("/api/cart/quote", new
        {
            items = new[] { new { productId = product, quantity = -5m } }
        });
        Assert.False(negative.IsSuccessStatusCode, "a negative quantity must be refused");
    }

    [Fact]
    public async Task An_order_for_an_unpublished_product_is_refused()
    {
        var customer = await TestData.RegisterCustomerAsync(_fixture);
        var delivery = await TestData.CreateDeliveryAsync(_fixture.BackOffice, "تهران");
        var unknown = Guid.NewGuid();

        var (response, _) = await TestData.PlaceOrderAsync(customer, unknown, 1, delivery.ZoneId, delivery.MethodId);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var detail = (await response.JsonAsync()).GetProperty("detail").GetString();
        Assert.Contains("پیدا نشد", detail);
    }
}
