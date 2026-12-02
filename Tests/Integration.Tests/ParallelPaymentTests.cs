using System.Net;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

/// <summary>
/// §13.5: the money paths. A gateway retries its callback, a buyer double-clicks, and the same
/// refund is requested from several tabs — none of those may create a second payment or refund more
/// than was paid (D-08, D-15).
/// </summary>
[Collection(IntegrationCollection.Name)]
public sealed class ParallelPaymentTests
{
    private readonly ApiFixture _fixture;

    public ParallelPaymentTests(ApiFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task A_duplicate_callback_creates_one_payment_one_invoice_and_one_sale()
    {
        // The order must still be awaiting payment: the gateway is retrying the callback for the
        // payment that was opened, not opening a second one.
        await TestData.EnsureSalesAccountsAsync(_fixture.Admin);
        var (productId, customer, orderId, channel) = await PendingBasketAsync(quantity: 2);
        var (token, signature) = await TestData.StartPaymentAsync(customer, orderId, channel);

        var callbacks = Enumerable.Range(0, 10)
            .Select(_ => TestData.ConfirmPaymentAsync(customer, token, signature))
            .ToArray();
        var answers = await Task.WhenAll(callbacks);
        foreach (var answer in answers)
            Assert.True(answer.StatusCode == HttpStatusCode.OK,
                $"a duplicate callback answered {(int)answer.StatusCode}: " +
                await answer.Content.ReadAsStringAsync());

        var transactions = await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order", ("@order", orderId));
        Assert.Equal(1L, transactions);

        var paidStatus = await Sql.ScalarAsync(
            // OrderStatus.Paid is 7; 3 is Processing, which a freshly paid order is not.
            "SELECT COUNT(*) FROM [Orders].[Orders] WHERE [Id] = @order AND [Status] = 7", ("@order", orderId));
        Assert.Equal(1m, paidStatus);

        var invoices = await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Accounting].[Invoices] WHERE [OrderId] = @order", ("@order", orderId));
        Assert.Equal(1L, invoices);

        // One invoice, one sales posting: a journal entry records the invoice it came from in
        // Source = 'invoice' plus the invoice id, so the pair is joined on that.
        var postings = await Sql.CountAsync(
            """
            SELECT COUNT(*) FROM [Accounting].[JournalEntries] entry
            WHERE entry.[Source] = N'invoice'
              AND entry.[SourceId] IN (SELECT invoice.[Id] FROM [Accounting].[Invoices] invoice
                                       WHERE invoice.[OrderId] = @order)
            """,
            ("@order", orderId));
        Assert.Equal(1L, postings);

        // Ten identical callbacks must release the held unit exactly once: the shelf drops by the
        // ordered quantity and the hold is gone, so a retried callback can never oversell (D-17).
        Assert.Equal(48m, await Sql.OnHandAsync(productId));
        Assert.Equal(0m, await Sql.ReservedAsync(productId));
    }

    [Fact]
    public async Task A_second_payment_for_the_same_order_is_refunded_to_the_wallet()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);

        var first = await TestData.StartPaymentAsync(customer, orderId, channel);
        // The buyer double-clicks: the storefront opens a second payment before the first callback lands.
        var second = await TestData.StartPaymentAsync(customer, orderId, channel);

        await (await TestData.ConfirmPaymentAsync(customer, first.Token, first.Signature))
            .ExpectAsync(HttpStatusCode.OK, "settle the first payment");
        var overpaid = await TestData.ConfirmPaymentAsync(customer, second.Token, second.Signature);
        await overpaid.ExpectAsync(HttpStatusCode.OK, "settle the second payment");

        // A successful Payments refund row alone does not prove wallet credit; assert the Loyalty ledger too.
        var refunds = await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[Refunds] WHERE [OrderId] = @order AND [Status] = 2",
            ("@order", orderId));
        Assert.Equal(1L, refunds);
        var refunded = await Sql.ScalarAsync(
            "SELECT COALESCE(SUM([Amount]), 0) FROM [Payments].[Refunds] WHERE [OrderId] = @order AND [Status] = 2",
            ("@order", orderId));
        var paid = await Sql.ScalarAsync(
            "SELECT COALESCE(SUM([Amount]), 0) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order AND [Status] = 2",
            ("@order", orderId));
        var creditedWalletMovements = await Sql.CountAsync(
            """
            SELECT COUNT(*) FROM [Loyalty].[WalletTransactions] wallet
            INNER JOIN [Orders].[Orders] orders ON orders.[CustomerId] = wallet.[UserId]
            WHERE orders.[Id] = @order
              AND wallet.[IdempotencyKey] = @walletKey
              AND wallet.[Amount] = @refundAmount
            """,
            ("@order", orderId),
            ("@walletKey", $"refund:overpay:{second.Token}"),
            ("@refundAmount", await Sql.ScalarAsync(
                "SELECT [Amount] FROM [Payments].[Refunds] WHERE [OrderId] = @order AND [Status] = 2",
                ("@order", orderId))));
        Assert.True(refunded > 0, "the duplicate payment must be refunded");
        Assert.True(paid >= refunded, "the refund may never exceed what was paid");
        Assert.Equal(1L, creditedWalletMovements);
    }

    [Fact]
    public async Task An_unavailable_gateway_keeps_the_order_payable_without_creating_a_transaction()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        Assert.Equal(2m, await Sql.ScalarAsync(
            "SELECT [Status] FROM [Orders].[Orders] WHERE [Id] = @order", ("@order", orderId)));
        using var factory = new UnavailablePaymentGatewayFactory();
        using var client = factory.CreateClient();
        var unavailableCustomer = new Session(client, customer.AccessToken);

        var response = await unavailableCustomer.PostJsonAsync("/api/payments/checkout", new { orderId, channelId = channel });

        Assert.True(response.StatusCode == HttpStatusCode.ServiceUnavailable,
            $"Expected 503, got {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        var problem = await response.JsonAsync();
        Assert.Equal("payment.gateway_unavailable", problem.GetProperty("code").GetString());
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order", ("@order", orderId)));
        Assert.Equal(2m, await Sql.ScalarAsync(
            "SELECT [Status] FROM [Orders].[Orders] WHERE [Id] = @order", ("@order", orderId)));
    }

    [Fact]
    public async Task Concurrent_refunds_never_refund_more_than_was_paid()
    {
        for (var run = 1; run <= 3; run++)
        {
        var (_, customer, orderId, channel) = await PaidBasketAsync(quantity: 1);
            var paid = await Sql.ScalarAsync(
                "SELECT COALESCE(SUM([Amount]), 0) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order AND [Status] = 2",
                ("@order", orderId));
            Assert.True(paid > 0, $"run {run}: the order must be paid before refunding");

            // Ten tabs, ten keys, each asking for the whole amount.
            var attempts = Enumerable.Range(0, 10).Select(_ => _fixture.BackOffice.PostJsonAsync(
                "/api/payments/refunds",
                new { orderId, amount = paid, destination = "Gateway", reason = "تست هم‌زمانی" },
                Guid.NewGuid().ToString("N"))).ToArray();
            var responses = await Task.WhenAll(attempts);

            Assert.All(responses, response => Assert.NotEqual(HttpStatusCode.InternalServerError, response.StatusCode));
            var refunded = await Sql.ScalarAsync(
                "SELECT COALESCE(SUM([Amount]), 0) FROM [Payments].[Refunds] WHERE [OrderId] = @order AND [Status] = 2",
                ("@order", orderId));
            var succeeded = responses.Count(response => response.StatusCode == HttpStatusCode.OK
                                                        || response.StatusCode == HttpStatusCode.Created);
            Assert.True(refunded <= paid,
                $"run {run}: refunded {refunded} exceeds paid {paid} ({succeeded} requests were accepted)");
            Assert.True(succeeded >= 1, $"run {run}: at least one refund must go through");
        }
    }

    private async Task<(Guid ProductId, Session Customer, Guid OrderId, Guid Channel)> PendingBasketAsync(decimal quantity)
    {
        var customer = await TestData.RegisterCustomerAsync(_fixture);
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse, location,
            1_500_000, stock: 50);
        var delivery = await TestData.CreateDeliveryAsync(_fixture.BackOffice, "تهران");
        var channel = await TestData.CreatePaymentChannelAsync(_fixture.BackOffice);

        var (placed, orderId) = await TestData.PlaceOrderAsync(customer, product, quantity, delivery.ZoneId,
            delivery.MethodId);
        await placed.ExpectAsync(HttpStatusCode.Created, "place an order awaiting payment");
        return (product, customer, orderId, channel);
    }

    private async Task<(Guid ProductId, Session Customer, Guid OrderId, Guid Channel)> PaidBasketAsync(decimal quantity)
    {
        var (productId, customer, orderId, channel) = await PendingBasketAsync(quantity);
        var (token, signature) = await TestData.StartPaymentAsync(customer, orderId, channel);
        var confirmed = await TestData.ConfirmPaymentAsync(customer, token, signature);
        await confirmed.ExpectAsync(HttpStatusCode.OK, $"pay order {orderId}");
        return (productId, customer, orderId, channel);
    }
}
