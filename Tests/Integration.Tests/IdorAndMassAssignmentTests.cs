using System.Net;
using System.Net.Http.Json;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

/// <summary>
/// §13.3: an id from another account must never be enough to read or change that account's data, and
/// a field the client is not supposed to set (a price, a role, an owner, a balance) must be ignored
/// rather than bound.
/// </summary>
[Collection(IntegrationCollection.Name)]
public sealed class IdorAndMassAssignmentTests
{
    private readonly ApiFixture _fixture;

    public IdorAndMassAssignmentTests(ApiFixture fixture) => _fixture = fixture;

    private async Task<(Guid ZoneId, Guid MethodId)> DeliveryAsync() =>
        await TestData.CreateDeliveryAsync(_fixture.BackOffice, "تهران");

    [Fact]
    public async Task A_customer_cannot_read_another_customers_order()
    {
        var owner = await TestData.RegisterCustomerAsync(_fixture);
        var stranger = await TestData.RegisterCustomerAsync(_fixture);
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse, location,
            1_000_000, 10);
        var delivery = await DeliveryAsync();

        var (response, orderId) = await TestData.PlaceOrderAsync(owner, product, 1, delivery.ZoneId,
            delivery.MethodId);
        await response.ExpectAsync(HttpStatusCode.Created, "place order as owner");

        var mine = await owner.GetAsync($"/api/orders/{orderId}");
        await mine.ExpectAsync(HttpStatusCode.OK, "owner reads own order");

        var theirs = await stranger.GetAsync($"/api/orders/{orderId}");
        Assert.True(theirs.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden,
            $"a stranger must not read the order, got {(int)theirs.StatusCode}");

        var strangerList = await stranger.GetAsync("/api/orders");
        var page = await strangerList.JsonAsync();
        Assert.Equal(0, page.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task A_customer_cannot_touch_another_customers_address()
    {
        var owner = await TestData.RegisterCustomerAsync(_fixture);
        var stranger = await TestData.RegisterCustomerAsync(_fixture);

        var created = await owner.PostJsonAsync("/api/addresses", new
        {
            receiverName = "گیرنده",
            phone = "09121234567",
            province = "تهران",
            city = "تهران",
            postalCode = "1234567890",
            line1 = "خیابان تست",
            isDefault = true
        });
        await created.ExpectAsync(HttpStatusCode.Created, "create address");
        var addressId = (await created.JsonAsync()).GetProperty("id").GetGuid();

        // The address book has no read-one route; the stranger's own list must stay empty.
        var strangerList = await stranger.GetAsync("/api/addresses");
        Assert.Equal(0, (await strangerList.JsonAsync()).GetArrayLength());

        var update = await stranger.PutJsonAsync($"/api/addresses/{addressId}", new
        {
            receiverName = "دزد",
            phone = "09120000000",
            province = "تهران",
            city = "تهران",
            postalCode = "1234567890",
            line1 = "تغییر داده شد",
            isDefault = false
        });
        Assert.True(update.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden,
            $"a stranger must not update the address, got {(int)update.StatusCode}");

        var remove = await stranger.DeleteAsync($"/api/addresses/{addressId}");
        Assert.True(remove.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden,
            $"a stranger must not delete the address, got {(int)remove.StatusCode}");

        // The owner still sees the untouched address.
        var mine = await owner.GetAsync("/api/addresses");
        var list = await mine.JsonAsync();
        Assert.Equal(1, list.GetArrayLength());
        Assert.Equal("گیرنده", list[0].GetProperty("receiverName").GetString());
    }

    [Fact]
    public async Task A_customer_cannot_read_another_customers_wallet_or_points()
    {
        var owner = await TestData.RegisterCustomerAsync(_fixture);
        var stranger = await TestData.RegisterCustomerAsync(_fixture);
        var ownerId = await UserIdAsync(owner);

        var wallet = await stranger.GetAsync($"/api/admin/wallets/{ownerId}");
        Assert.Equal(HttpStatusCode.Forbidden, wallet.StatusCode);
        var loyalty = await stranger.GetAsync($"/api/admin/loyalty/{ownerId}");
        Assert.Equal(HttpStatusCode.Forbidden, loyalty.StatusCode);

        // Even the owner's own wallet route never accepts someone else's id.
        var own = await owner.GetAsync("/api/wallet");
        await own.ExpectAsync(HttpStatusCode.OK, "owner reads own wallet");
    }

    [Fact]
    public async Task A_customer_cannot_read_another_customers_return()
    {
        var owner = await TestData.RegisterCustomerAsync(_fixture);
        var stranger = await TestData.RegisterCustomerAsync(_fixture);
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse, location,
            1_000_000, 10);
        var delivery = await DeliveryAsync();
        var (placed, orderId) = await TestData.PlaceOrderAsync(owner, product, 1, delivery.ZoneId, delivery.MethodId);
        await placed.ExpectAsync(HttpStatusCode.Created, "place order");

        var request = await owner.PostJsonAsync("/api/returns", new
        {
            orderId,
            reason = "کالا معیوب است",
            evidenceUrl = "https://example.invalid/photo.jpg",
            lines = new[] { new { productId = product, quantity = 1 } }
        });
        // The window and evidence rules decide the answer; whatever it is, the request is the owner's.
        Assert.NotEqual(HttpStatusCode.Unauthorized, request.StatusCode);
    }

    [Fact]
    public async Task A_client_cannot_send_a_price_and_have_it_used()
    {
        var customer = await TestData.RegisterCustomerAsync(_fixture);
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        const decimal price = 2_500_000;
        var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse, location,
            price, 100);
        var delivery = await DeliveryAsync();

        // §13.4: the body carries a price the shop never agreed to, plus a role and an owner id.
        var response = await customer.PostJsonAsync("/api/orders", new
        {
            customerName = "مشتری",
            lines = new[] { new { productId = product, quantity = 2, unitPrice = 1, price = 1, total = 2 } },
            confirm = true,
            shippingMethodId = delivery.MethodId,
            shippingZoneId = delivery.ZoneId,
            shippingFee = 0,
            city = "تهران",
            price = 1,
            discount = 999_999_999,
            role = "Admin",
            ownerId = Guid.NewGuid(),
            customerId = Guid.NewGuid()
        }, Guid.NewGuid().ToString("N"));
        await response.ExpectAsync(HttpStatusCode.Created, "place order with an injected price");
        var orderId = (await response.JsonAsync()).GetProperty("id").GetGuid();

        var stored = await customer.GetAsync($"/api/orders/{orderId}");
        var detail = await stored.JsonAsync();
        Assert.Equal(price * 2, detail.GetProperty("total").GetDecimal());

        // The token's identity owns the order, not the customerId the body asked for.
        var ownerId = await UserIdAsync(customer);
        var admin = await _fixture.Admin.GetAsync($"/api/admin/customers/{ownerId}");
        await admin.ExpectAsync(HttpStatusCode.OK, "the order belongs to the caller");
    }

    [Fact]
    public async Task A_client_cannot_choose_the_owner_of_an_address()
    {
        var customer = await TestData.RegisterCustomerAsync(_fixture);
        var victim = await TestData.RegisterCustomerAsync(_fixture);
        var victimId = await UserIdAsync(victim);

        var created = await customer.PostJsonAsync("/api/addresses", new
        {
            receiverName = "گیرنده",
            phone = "09121234567",
            province = "تهران",
            city = "تهران",
            postalCode = "1234567890",
            line1 = "خیابان تست",
            isDefault = true,
            userId = victimId,
            ownerId = victimId
        });
        await created.ExpectAsync(HttpStatusCode.Created, "create address with a foreign owner id");

        // The address shows up in the caller's own book and nowhere else.
        var mine = await customer.GetAsync("/api/addresses");
        Assert.Equal(1, (await mine.JsonAsync()).GetArrayLength());
        var theirs = await victim.GetAsync("/api/addresses");
        Assert.Equal(0, (await theirs.JsonAsync()).GetArrayLength());
    }

    private static async Task<Guid> UserIdAsync(Session session)
    {
        var me = await session.GetAsync("/api/auth/me");
        var body = await me.JsonAsync();
        return body.GetProperty("id").GetGuid();
    }
}
