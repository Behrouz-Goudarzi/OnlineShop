using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

[Collection(IntegrationCollection.Name)]
public sealed class CheckoutOrderIdempotencyTests
{
    private readonly ApiFixture _fixture;

    public CheckoutOrderIdempotencyTests(ApiFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task A_lost_checkout_response_replays_the_committed_order_and_single_stock_hold()
    {
        var customer = await TestData.RegisterCustomerAsync(_fixture);
        var addressId = await CreateAddressAsync(customer);
        var locationId = await TestData.CreateLocationAsync(_fixture.Warehouse);
        var productId = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse,
            locationId, price: 1_000_000, stock: 10);
        var delivery = await TestData.CreateDeliveryAsync(_fixture.BackOffice, "تهران");
        var channelId = await TestData.CreatePaymentChannelAsync(_fixture.BackOffice);
        var key = Guid.NewGuid().ToString("N");
        var request = CheckoutRequest(addressId, productId, delivery.ZoneId, delivery.MethodId, channelId);

        var reservedBefore = await ReadActiveReservationQuantityAsync(productId);

        using var first = await customer.PostJsonAsync("/api/checkout/orders", request, key);
        await first.ExpectAsync(HttpStatusCode.Created, "commit the first checkout order");

        // A fresh HTTP request retries the same prebuilt intent. The first receipt is not read or
        // used to construct the retry, modeling a committed response that never reached the page.
        using var replay = await customer.PostJsonAsync("/api/checkout/orders", request, key);
        await replay.ExpectAsync(HttpStatusCode.Created, "replay the committed checkout order");

        Assert.Equal(1L, await CountOrdersByKeyAsync(key));
        Assert.Equal(1m, await ReadActiveReservationQuantityAsync(productId) - reservedBefore);

        var firstOrderId = (await first.JsonAsync()).GetProperty("id").GetGuid();
        var replayedOrderId = (await replay.JsonAsync()).GetProperty("id").GetGuid();
        Assert.Equal(firstOrderId, replayedOrderId);
    }

    [Fact]
    public async Task Concurrent_identical_checkout_requests_create_one_order_and_one_stock_hold()
    {
        var customer = await TestData.RegisterCustomerAsync(_fixture);
        var addressId = await CreateAddressAsync(customer);
        var locationId = await TestData.CreateLocationAsync(_fixture.Warehouse);
        var productId = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse,
            locationId, price: 1_000_000, stock: 10);
        var delivery = await TestData.CreateDeliveryAsync(_fixture.BackOffice, "تهران");
        var channelId = await TestData.CreatePaymentChannelAsync(_fixture.BackOffice);
        var key = Guid.NewGuid().ToString("N");
        var request = CheckoutRequest(addressId, productId, delivery.ZoneId, delivery.MethodId, channelId);

        var reservedBefore = await ReadActiveReservationQuantityAsync(productId);
        var responses = await Task.WhenAll(
            customer.PostJsonAsync("/api/checkout/orders", request, key),
            customer.PostJsonAsync("/api/checkout/orders", request, key));

        try
        {
            Assert.All(responses, response => Assert.Equal(HttpStatusCode.Created, response.StatusCode));
            Assert.Equal(1L, await CountOrdersByKeyAsync(key));
            Assert.Equal(1m, await ReadActiveReservationQuantityAsync(productId) - reservedBefore);

            var orderIds = await Task.WhenAll(responses.Select(async response =>
                (await response.JsonAsync()).GetProperty("id").GetGuid()));
            Assert.Single(orderIds.Distinct());
        }
        finally
        {
            foreach (var response in responses) response.Dispose();
        }
    }

    [Fact]
    public async Task A_lost_checkout_response_replays_one_slot_and_coupon_reservation()
    {
        var customer = await TestData.RegisterCustomerAsync(_fixture);
        var addressId = await CreateAddressAsync(customer);
        var locationId = await TestData.CreateLocationAsync(_fixture.Warehouse);
        var productId = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse,
            locationId, price: 1_000_000, stock: 10);
        var delivery = await TestData.CreateDeliveryAsync(_fixture.BackOffice, "تهران");
        var channelId = await TestData.CreatePaymentChannelAsync(_fixture.BackOffice);
        var slotId = await TestData.CreateSlotAsync(_fixture.BackOffice, capacity: 3);
        var (couponId, couponCode) = await TestData.CreateCouponAsync(_fixture.Admin, "FixedAmount", 100_000);
        var date = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3));
        var key = Guid.NewGuid().ToString("N");
        var request = CheckoutRequest(addressId, productId, delivery.ZoneId, delivery.MethodId, channelId,
            slotId, date, couponCode);

        var ordersBefore = await CountOrdersByKeyAsync(key);
        var stockBefore = await ReadActiveReservationQuantityAsync(productId);
        var slotBefore = await ReadSlotReservedAsync(slotId, date);
        var couponRowsBefore = await CountCouponRedemptionsAsync(couponId);
        var couponUsedBefore = await ReadCouponUsedCountAsync(couponId);

        using var first = await customer.PostJsonAsync("/api/checkout/orders", request, key);
        await first.ExpectAsync(HttpStatusCode.Created, "commit checkout with a slot and coupon");

        // Retry the original intent after commit; the first receipt is not used to build the retry.
        using var replay = await customer.PostJsonAsync("/api/checkout/orders", request, key);
        await replay.ExpectAsync(HttpStatusCode.Created, "replay checkout with a slot and coupon");

        Assert.Equal(0L, ordersBefore);
        Assert.Equal(1L, await CountOrdersByKeyAsync(key));
        Assert.Equal(1m, await ReadActiveReservationQuantityAsync(productId) - stockBefore);
        Assert.Equal(slotBefore + 1, await ReadSlotReservedAsync(slotId, date));
        Assert.Equal(couponRowsBefore + 1, await CountCouponRedemptionsAsync(couponId));
        var winningOrderId = await ReadOrderIdByKeyAsync(key);
        Assert.Equal(1L, await CountReservedCouponRedemptionsAsync(couponId, winningOrderId));
        Assert.Equal(couponUsedBefore, await ReadCouponUsedCountAsync(couponId));

        var firstOrderId = (await first.JsonAsync()).GetProperty("id").GetGuid();
        var replayedOrderId = (await replay.JsonAsync()).GetProperty("id").GetGuid();
        Assert.Equal(winningOrderId, firstOrderId);
        Assert.Equal(firstOrderId, replayedOrderId);
    }

    [Fact]
    public async Task Concurrent_identical_checkout_requests_reserve_one_slot_and_coupon()
    {
        var customer = await TestData.RegisterCustomerAsync(_fixture);
        var addressId = await CreateAddressAsync(customer);
        var locationId = await TestData.CreateLocationAsync(_fixture.Warehouse);
        var productId = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse,
            locationId, price: 1_000_000, stock: 10);
        var delivery = await TestData.CreateDeliveryAsync(_fixture.BackOffice, "تهران");
        var channelId = await TestData.CreatePaymentChannelAsync(_fixture.BackOffice);
        var slotId = await TestData.CreateSlotAsync(_fixture.BackOffice, capacity: 3);
        var (couponId, couponCode) = await TestData.CreateCouponAsync(_fixture.Admin, "FixedAmount", 100_000);
        var date = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3));
        var key = Guid.NewGuid().ToString("N");
        var request = CheckoutRequest(addressId, productId, delivery.ZoneId, delivery.MethodId, channelId,
            slotId, date, couponCode);

        var ordersBefore = await CountOrdersByKeyAsync(key);
        var stockBefore = await ReadActiveReservationQuantityAsync(productId);
        var slotBefore = await ReadSlotReservedAsync(slotId, date);
        var couponRowsBefore = await CountCouponRedemptionsAsync(couponId);
        var couponUsedBefore = await ReadCouponUsedCountAsync(couponId);

        var responses = await Task.WhenAll(
            customer.PostJsonAsync("/api/checkout/orders", request, key),
            customer.PostJsonAsync("/api/checkout/orders", request, key));

        try
        {
            Assert.All(responses, response => Assert.Equal(HttpStatusCode.Created, response.StatusCode));
            Assert.Equal(0L, ordersBefore);
            Assert.Equal(1L, await CountOrdersByKeyAsync(key));
            Assert.Equal(1m, await ReadActiveReservationQuantityAsync(productId) - stockBefore);
            Assert.Equal(slotBefore + 1, await ReadSlotReservedAsync(slotId, date));
            Assert.Equal(couponRowsBefore + 1, await CountCouponRedemptionsAsync(couponId));
            var winningOrderId = await ReadOrderIdByKeyAsync(key);
            Assert.Equal(1L, await CountReservedCouponRedemptionsAsync(couponId, winningOrderId));
            Assert.Equal(couponUsedBefore, await ReadCouponUsedCountAsync(couponId));

            var orderIds = await Task.WhenAll(responses.Select(async response =>
                (await response.JsonAsync()).GetProperty("id").GetGuid()));
            Assert.All(orderIds, orderId => Assert.Equal(winningOrderId, orderId));
            Assert.Single(orderIds.Distinct());
        }
        finally
        {
            foreach (var response in responses) response.Dispose();
        }
    }

    private async Task<Guid> CreateAddressAsync(Session customer)
    {
        using var response = await customer.PostJsonAsync("/api/addresses", new
        {
            receiverName = "مشتری تست",
            phone = "09120000000",
            province = "تهران",
            city = "تهران",
            postalCode = "1234567890",
            line1 = "نشانی تست"
        });
        await response.ExpectAsync(HttpStatusCode.Created, "create an address owned by the checkout customer");
        return (await response.JsonAsync()).GetProperty("id").GetGuid();
    }

    private static object CheckoutRequest(Guid addressId, Guid productId, Guid zoneId, Guid methodId,
        Guid channelId, Guid? slotId = null, DateOnly? date = null, string? couponCode = null) => new
    {
        addressId,
        paymentChannelId = channelId,
        items = new[] { new { productId, quantity = 1m } },
        shippingMethodId = methodId,
        shippingZoneId = zoneId,
        deliverySlotId = slotId,
        deliveryDate = date,
        couponCode
    };

    private Task<long> CountOrdersByKeyAsync(string key) => ReadScalarAsync<long>(
        "OnlineShop.Services.Orders.Persistence.OrdersDbContext",
        $"SELECT COUNT_BIG(*) AS [Value] FROM [Orders].[Orders] WHERE [IdempotencyKey] = {key}");

    private Task<decimal> ReadActiveReservationQuantityAsync(Guid productId)
    {
        FormattableString query = $"SELECT COALESCE(SUM([Quantity]), 0) AS [Value] FROM [Inventory].[StockReservations] WHERE [ProductId] = {productId} AND [Status] = 1 AND [ExpiresAt] > SYSDATETIMEOFFSET()";
        return ReadScalarAsync<decimal>("OnlineShop.Services.Inventory.Persistence.InventoryDbContext", query);
    }

    private Task<Guid> ReadOrderIdByKeyAsync(string key) => ReadScalarAsync<Guid>(
        "OnlineShop.Services.Orders.Persistence.OrdersDbContext",
        $"SELECT [Id] AS [Value] FROM [Orders].[Orders] WHERE [IdempotencyKey] = {key}");

    private Task<int> ReadSlotReservedAsync(Guid slotId, DateOnly date)
    {
        FormattableString query = $"SELECT COALESCE((SELECT [Reserved] FROM [Shipping].[DeliverySlotLoads] WHERE [SlotId] = {slotId} AND [Date] = {date}), 0) AS [Value]";
        return ReadScalarAsync<int>("OnlineShop.Services.Shipping.Persistence.ShippingDbContext", query);
    }

    private Task<long> CountCouponRedemptionsAsync(Guid couponId) => ReadScalarAsync<long>(
        "OnlineShop.Services.Promotions.Persistence.PromotionsDbContext",
        $"SELECT COUNT_BIG(*) AS [Value] FROM [dbo].[CouponRedemptions] WHERE [CouponId] = {couponId}");

    private Task<long> CountReservedCouponRedemptionsAsync(Guid couponId, Guid orderId) => ReadScalarAsync<long>(
        "OnlineShop.Services.Promotions.Persistence.PromotionsDbContext",
        $"SELECT COUNT_BIG(*) AS [Value] FROM [dbo].[CouponRedemptions] WHERE [CouponId] = {couponId} AND [OrderId] = {orderId} AND [Status] = 1");

    private Task<int> ReadCouponUsedCountAsync(Guid couponId) => ReadScalarAsync<int>(
        "OnlineShop.Services.Promotions.Persistence.PromotionsDbContext",
        $"SELECT [UsedCount] AS [Value] FROM [dbo].[Coupons] WHERE [Id] = {couponId}");

    private async Task<T> ReadScalarAsync<T>(string contextTypeName, FormattableString query)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var contextType = AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType(contextTypeName, throwOnError: false))
            .FirstOrDefault(type => type is not null);
        Assert.NotNull(contextType);

        var context = Assert.IsAssignableFrom<DbContext>(scope.ServiceProvider.GetRequiredService(contextType));
        return await context.Database.SqlQuery<T>(query).SingleAsync();
    }
}
