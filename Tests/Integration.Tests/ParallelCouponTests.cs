using System.Net;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

/// <summary>
/// §13.5 (P-CPN-RACE-01): the global limit of a coupon is counted with a conditional update at the
/// moment payment succeeds, so two buyers can never both take the last use (D-10). Each round pays
/// every basket at the same instant and then checks the counter in the database.
/// </summary>
[Collection(IntegrationCollection.Name)]
public sealed class ParallelCouponTests
{
    private const int Buyers = 8;
    private const int GlobalLimit = 3;
    private const int Repetitions = 3;
    private const decimal Discount = 100_000;

    private readonly ApiFixture _fixture;

    public ParallelCouponTests(ApiFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task A_global_limit_is_never_exceeded_by_concurrent_payments()
    {
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        var delivery = await TestData.CreateDeliveryAsync(_fixture.BackOffice, "تهران");
        var channel = await TestData.CreatePaymentChannelAsync(_fixture.BackOffice);
        var customers = new List<Session>();
        for (var i = 0; i < Buyers; i++)
            customers.Add(await TestData.RegisterCustomerAsync(_fixture));

        for (var run = 1; run <= Repetitions; run++)
        {
            // A basket worth more than the discount, so the discount is fully used and the coupon
            // never pushes the line below zero.
            var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse,
                location, price: 1_000_000, stock: Buyers * 2);
            var (coupon, code) = await TestData.CreateCouponAsync(_fixture.Admin, "FixedAmount", Discount,
                globalLimit: GlobalLimit);

            using (var couponQuote = await _fixture.Anonymous.PostJsonAsync("/api/cart/coupon", new
                   {
                       code,
                       items = new[] { new { productId = product, quantity = 1m } }
                   }))
            {
                await couponQuote.ExpectAsync(HttpStatusCode.OK, $"run {run}: quote the coupon discount");
                var quote = await couponQuote.JsonAsync();
                Assert.Equal(Discount, quote.GetProperty("coupon").GetProperty("discount").GetDecimal());
                Assert.Equal(1_000_000m - Discount,
                    quote.GetProperty("quote").GetProperty("total").GetDecimal());
            }

            var orders = new List<(Session Customer, Guid OrderId, decimal Total)>();
            for (var i = 0; i < Buyers; i++)
            {
                var (placed, orderId) = await TestData.PlaceOrderAsync(customers[i], product, 1, delivery.ZoneId,
                    delivery.MethodId, couponCode: code);
                await placed.ExpectAsync(HttpStatusCode.Created, $"run {run}: place order with the coupon");
                var total = (await placed.JsonAsync()).GetProperty("total").GetDecimal();
                Assert.Equal(1_000_000m - Discount, total);
                orders.Add((customers[i], orderId, total));
            }

            var payments = new List<Task<HttpResponseMessage>>();
            foreach (var (customer, orderId, _) in orders)
            {
                var (token, signature) = await TestData.StartPaymentAsync(customer, orderId, channel);
                payments.Add(TestData.ConfirmPaymentAsync(customer, token, signature));
            }

            var confirmations = await Task.WhenAll(payments);
            Assert.All(confirmations, confirmation => Assert.Equal(HttpStatusCode.OK, confirmation.StatusCode));

            var used = await Sql.ScalarAsync("SELECT [UsedCount] FROM [dbo].[Coupons] WHERE [Id] = @coupon",
                ("@coupon", coupon));
            var consumed = await Sql.CountAsync(
                "SELECT COUNT(*) FROM [dbo].[CouponRedemptions] WHERE [CouponId] = @coupon AND [Status] = 2",
                ("@coupon", coupon));
            var released = await Sql.CountAsync(
                "SELECT COUNT(*) FROM [dbo].[CouponRedemptions] WHERE [CouponId] = @coupon AND [Status] = 3",
                ("@coupon", coupon));
            var redemptionRows = await Sql.CountAsync(
                "SELECT COUNT(*) FROM [dbo].[CouponRedemptions] WHERE [CouponId] = @coupon",
                ("@coupon", coupon));
            var exactRedemptionAmounts = await Sql.CountAsync(
                "SELECT COUNT(*) FROM [dbo].[CouponRedemptions] WHERE [CouponId] = @coupon AND [Amount] = @amount",
                ("@coupon", coupon), ("@amount", Discount));
            var unexpectedRedemptionAmounts = await Sql.CountAsync(
                "SELECT COUNT(*) FROM [dbo].[CouponRedemptions] WHERE [CouponId] = @coupon AND [Amount] <> @amount",
                ("@coupon", coupon), ("@amount", Discount));
            var discountedOrders = await Sql.CountAsync(
                "SELECT COUNT(*) FROM [Orders].[Orders] WHERE [CouponId] = @coupon AND [OrderDiscount] = @amount",
                ("@coupon", coupon), ("@amount", Discount));
            var successfulCouponPayments = await Sql.CountAsync(
                "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] payment " +
                "INNER JOIN [dbo].[CouponRedemptions] redemption ON redemption.[OrderId] = payment.[OrderId] " +
                "WHERE redemption.[CouponId] = @coupon AND payment.[Status] = 2",
                ("@coupon", coupon));
            // The checkout displays TOM, while the gateway transaction is recorded in IRR.
            var successfulPaymentsAtQuotedTotal = await Sql.CountAsync(
                "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] payment " +
                "INNER JOIN [dbo].[CouponRedemptions] redemption ON redemption.[OrderId] = payment.[OrderId] " +
                "WHERE redemption.[CouponId] = @coupon AND payment.[Status] = 2 AND payment.[Amount] = @amount",
                ("@coupon", coupon), ("@amount", orders[0].Total * 10m));

            Assert.Equal(GlobalLimit, used);
            Assert.Equal(GlobalLimit, consumed);
            Assert.Equal(Buyers - GlobalLimit, released);
            Assert.Equal(Buyers, redemptionRows);
            Assert.Equal(Buyers, exactRedemptionAmounts);
            Assert.Equal(0L, unexpectedRedemptionAmounts);
            Assert.Equal(Buyers, discountedOrders);
            Assert.Equal(Buyers, successfulCouponPayments);
            Assert.Equal(Buyers, successfulPaymentsAtQuotedTotal);
        }
    }

    [Fact]
    public async Task A_per_user_limit_holds_under_repeated_attempts()
    {
        var customer = await TestData.RegisterCustomerAsync(_fixture);
        var other = await TestData.RegisterCustomerAsync(_fixture);
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse, location,
            1_000_000, stock: 20);
        var (_, code) = await TestData.CreateCouponAsync(_fixture.Admin, "FixedAmount", Discount, perUserLimit: 1);
        var delivery = await TestData.CreateDeliveryAsync(_fixture.BackOffice, "تهران");
        var channel = await TestData.CreatePaymentChannelAsync(_fixture.BackOffice);

        var first = await TestData.PlaceOrderAsync(customer, product, 1, delivery.ZoneId, delivery.MethodId,
            couponCode: code);
        await first.Response.ExpectAsync(HttpStatusCode.Created, "first use of the coupon");
        var (token, signature) = await TestData.StartPaymentAsync(customer, first.OrderId, channel);
        await (await TestData.ConfirmPaymentAsync(customer, token, signature))
            .ExpectAsync(HttpStatusCode.OK, "pay the first coupon order");

        // The same shopper tries again: the coupon must be refused now that the use is counted.
        var second = await TestData.PlaceOrderAsync(customer, product, 1, delivery.ZoneId, delivery.MethodId,
            couponCode: code);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, second.Response.StatusCode);
        Assert.Equal("coupon.usage_limit", await second.Response.ProblemCodeAsync());

        // Another shopper may still use it, so the coupon itself is not exhausted.
        var third = await TestData.PlaceOrderAsync(other, product, 1, delivery.ZoneId, delivery.MethodId,
            couponCode: code);
        await third.Response.ExpectAsync(HttpStatusCode.Created, "another shopper may use the coupon once");
    }

    [Fact]
    public async Task An_expired_or_disabled_coupon_is_refused_at_order_time()
    {
        var customer = await TestData.RegisterCustomerAsync(_fixture);
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse, location,
            1_000_000, stock: 10);
        var delivery = await TestData.CreateDeliveryAsync(_fixture.BackOffice, "تهران");

        var expired = await TestData.CreateCouponCodeAsync(_fixture.Admin, "FixedAmount", Discount,
            endsAt: DateTimeOffset.UtcNow.AddMinutes(-1));
        var attempt = await TestData.PlaceOrderAsync(customer, product, 1, delivery.ZoneId, delivery.MethodId,
            couponCode: expired);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, attempt.Response.StatusCode);
        Assert.Equal("coupon.invalid", await attempt.Response.ProblemCodeAsync());

        // Below the minimum subtotal the coupon is refused too, and the refusal is the coupon rule.
        var minimum = await TestData.CreateCouponCodeAsync(_fixture.Admin, "FixedAmount", Discount,
            minimumSubtotal: 5_000_000);
        var small = await TestData.PlaceOrderAsync(customer, product, 1, delivery.ZoneId, delivery.MethodId,
            couponCode: minimum);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, small.Response.StatusCode);
    }

    [Fact]
    public async Task Cart_quote_rejects_inactive_expired_and_exhausted_coupons()
    {
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse,
            location, 1_000_000, stock: 1);

        var (inactiveId, inactiveCode) = await TestData.CreateCouponAsync(_fixture.Admin, "FixedAmount", Discount);
        using (var disabled = await _fixture.Admin.PostJsonAsync($"/api/admin/coupons/{inactiveId}/status",
                   new { status = 3 }))
            await disabled.ExpectAsync(HttpStatusCode.OK, "disable coupon before cart quote");

        var expiredCode = await TestData.CreateCouponCodeAsync(_fixture.Admin, "FixedAmount", Discount,
            endsAt: DateTimeOffset.UtcNow.AddMinutes(-1));

        var (exhaustedId, exhaustedCode) = await TestData.CreateCouponAsync(_fixture.Admin, "FixedAmount",
            Discount, globalLimit: 1);
        Assert.Equal(1, await Sql.StatementAsync(
            "UPDATE [dbo].[Coupons] SET [UsedCount] = [GlobalLimit] WHERE [Id] = @coupon",
            ("@coupon", exhaustedId)));

        await AssertCartCouponRejectedAsync(inactiveCode, "coupon.invalid");
        await AssertCartCouponRejectedAsync(expiredCode, "coupon.invalid");
        await AssertCartCouponRejectedAsync(exhaustedCode, "coupon.usage_limit");

        async Task AssertCartCouponRejectedAsync(string code, string expectedCode)
        {
            using var response = await _fixture.Anonymous.PostJsonAsync("/api/cart/coupon", new
            {
                code,
                items = new[] { new { productId = product, quantity = 1m } }
            });

            Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
            Assert.Equal(expectedCode, await response.ProblemCodeAsync());
        }
    }
}
