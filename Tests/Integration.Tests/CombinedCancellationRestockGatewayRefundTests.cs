using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OnlineShop.Integration.Tests.Infrastructure;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Services.Orders.Persistence;
using OnlineShop.Services.Payments;
using OnlineShop.Services.Payments.Domain.Refunds;
using OnlineShop.Services.Payments.Domain.Refunds.Enumerations;
using OnlineShop.Services.Payments.Domain.Refunds.StronglyTypeds;
using OnlineShop.Services.Payments.Domain.Transactions;
using OnlineShop.Services.Payments.Domain.Transactions.Enumerations;
using OnlineShop.Services.Payments.Persistence;
using OnlineShop.Services.Loyalty.Domain.Wallets;
using OnlineShop.Services.Loyalty.Persistence;
using OnlineShop.Services.Payments.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

public sealed class CombinedCancellationRestockGatewayRefundTests
{
    [LocalDbMigrationFact]
    public async Task Paid_line_cancellation_restocks_once_and_can_be_refunded_manually_to_its_original_gateway()
    {
        var gateway = new RecordingGateway();
        using var factory = new CombinedFlowApiFactory(gateway);
        await AssertFreshLocalDatabaseAsync(factory);
        using var anonymous = factory.CreateClient();
        using var warmup = await anonymous.GetAsync("/api/catalog/categories");
        Assert.True(warmup.IsSuccessStatusCode, await warmup.Content.ReadAsStringAsync());

        var admin = await LoginAsync(factory, "admin@onlineshop.local", backOffice: true);
        var warehouse = await LoginAsync(factory, "warehouse@onlineshop.local", backOffice: true);
        var customer = await LoginAsync(factory, "customer@onlineshop.local", backOffice: false);
        await TestData.EnsureSalesAccountsAsync(admin);
        var channelId = await TestData.CreatePaymentChannelAsync(admin);
        var locationId = await TestData.CreateLocationAsync(warehouse);
        var productId = await TestData.CreateSellableProductAsync(admin, warehouse, locationId,
            price: 1_500_000m, stock: 5);
        var delivery = await TestData.CreateDeliveryAsync(admin, "تهران");
        var (placed, orderId) = await TestData.PlaceOrderAsync(customer, productId, 2,
            delivery.ZoneId, delivery.MethodId);
        await placed.ExpectAsync(HttpStatusCode.Created, "place a two-unit order for the combined flow");

        Assert.Equal(1, await StatementAsync(factory.InstanceConnectionString,
            "UPDATE [Orders].[Orders] SET [Currency] = N'IRR' WHERE [Id] = @order", ("@order", orderId)));
        var (token, signature) = await TestData.StartPaymentAsync(customer, orderId, channelId);
        var payment = await PaymentForTokenAsync(factory, token);
        Assert.Equal(3_000_000m, payment.Amount);
        Assert.Equal("IRR", payment.Currency);
        Assert.Equal(new GatewayStartCall(payment.Amount, payment.Currency), gateway.LastStart);

        using var callback = await TestData.ConfirmPaymentAsync(customer, token, signature);
        await callback.ExpectAsync(HttpStatusCode.OK, "settle the order using the recorded gateway token");
        var trialBalanceAfterSale = await ReadTrialBalanceAsync(admin);
        AssertTrialBalanceBalanced(trialBalanceAfterSale);
        Assert.NotEmpty(trialBalanceAfterSale);
        await using (var settledScope = factory.Services.CreateAsyncScope())
        {
            var orders = settledScope.ServiceProvider.GetRequiredService<OrdersDbContext>();
            var order = await orders.Set<Order>().AsNoTracking().Include(item => item.Lines)
                .SingleAsync(item => item.Id == OrderId.From(orderId));
            Assert.Equal(payment.Id.Value, order.SettledPaymentTransactionId);
            Assert.Equal(payment.Amount, order.Total);
            Assert.Equal(payment.Currency, order.Currency.Code);
        }

        Guid orderLineId;
        await using (var orderScope = factory.Services.CreateAsyncScope())
        {
            var order = await orderScope.ServiceProvider.GetRequiredService<OrdersDbContext>()
                .Set<Order>().AsNoTracking().Include(item => item.Lines)
                .SingleAsync(item => item.Id == OrderId.From(orderId));
            orderLineId = Assert.Single(order.Lines).Id.Value;
        }

        var cancellationKey = Guid.NewGuid();
        using var cancellation = await admin.PostJsonAsync($"/api/v2/orders/{orderId}/cancel-lines",
            new { lines = new[] { new { orderLineId, quantity = 1m } }, reason = "OS-117 test cancellation" },
            cancellationKey.ToString("D"));
        await cancellation.ExpectAsync(HttpStatusCode.OK, "cancel one paid order unit and deliver its restock");
        using var cancellationJson = JsonDocument.Parse(await cancellation.Content.ReadAsStringAsync());
        var cancellationBody = cancellationJson.RootElement;
        Assert.Equal("confirmed", cancellationBody.GetProperty("code").GetString());
        Assert.True(cancellationBody.GetProperty("cancellationApplied").GetBoolean());
        Assert.True(cancellationBody.GetProperty("restockConfirmed").GetBoolean());
        var operationId = cancellationBody.GetProperty("operationId").GetGuid();
        var canceledAmount = cancellationBody.GetProperty("canceledAmount").GetDecimal();
        Assert.Equal(1_500_000m, canceledAmount);
        Assert.Equal(1, cancellationBody.GetProperty("restockedLines").GetInt32());

        using var cancellationReplay = await admin.PostJsonAsync($"/api/v2/orders/{orderId}/cancel-lines",
            new { lines = new[] { new { orderLineId, quantity = 1m } }, reason = "OS-117 test cancellation" },
            cancellationKey.ToString("D"));
        await cancellationReplay.ExpectAsync(HttpStatusCode.OK, "replay the same cancellation request");
        using var replayJson = JsonDocument.Parse(await cancellationReplay.Content.ReadAsStringAsync());
        Assert.Equal(operationId, replayJson.RootElement.GetProperty("operationId").GetGuid());
        Assert.Equal(1, await ScalarAsync<long>(factory.InstanceConnectionString,
            "SELECT COUNT_BIG(*) FROM [Inventory].[CancellationRestockReceipts] WHERE [OperationId] = @operation",
            ("@operation", operationId)));
        Assert.Equal(1m, await ScalarAsync<decimal>(factory.InstanceConnectionString,
            "SELECT COALESCE(SUM([Quantity]), 0) FROM [Inventory].[CancellationRestockReceiptLines] WHERE [OperationId] = @operation AND [ProductId] = @product",
            ("@operation", operationId), ("@product", productId)));
        Assert.Equal(1m, await ScalarAsync<decimal>(factory.InstanceConnectionString,
            "SELECT COALESCE(SUM([Quantity]), 0) FROM [Inventory].[StockLedgerEntries] WHERE [Reference] = @reference AND [ProductId] = @product AND [Kind] = 6",
            ("@reference", $"Cancellation {operationId:N}"), ("@product", productId)));

        var refundKey = $"os-117-gateway-{Guid.NewGuid():N}";
        using var refundResponse = await admin.PostJsonAsync("/api/payments/refunds",
            new { orderId, amount = canceledAmount, currency = payment.Currency, destination = "Gateway", reason = "OS-117 explicit gateway refund" },
            refundKey);
        await refundResponse.ExpectAsync(HttpStatusCode.OK, "explicitly refund canceled goods through the original gateway");
        using var refundJson = JsonDocument.Parse(await refundResponse.Content.ReadAsStringAsync());
        var refundBody = refundJson.RootElement;
        var refundId = refundBody.GetProperty("id").GetGuid();
        Assert.Equal(canceledAmount, refundBody.GetProperty("amount").GetDecimal());
        Assert.Equal(payment.Currency, refundBody.GetProperty("currency").GetString());
        Assert.Equal("Gateway", refundBody.GetProperty("destination").GetString());
        Assert.Equal("Succeeded", refundBody.GetProperty("status").GetString());
        Assert.Equal(new GatewayRefundCall(payment.Token, canceledAmount), Assert.Single(gateway.RefundCalls));

        await using (var evidenceScope = factory.Services.CreateAsyncScope())
        {
            var payments = evidenceScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var refund = await payments.Set<Refund>().AsNoTracking().SingleAsync(item =>
                item.Id == RefundId.From(refundId));
            Assert.Equal(payment.Id.Value, refund.PaymentTransactionId);
            Assert.Equal(canceledAmount, refund.Amount);
            Assert.Equal(payment.Currency, refund.Currency);
            Assert.Equal(RefundDestination.Gateway, refund.Destination);
            Assert.Equal(RefundStatus.Succeeded, refund.Status);

            var loyalty = evidenceScope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
            Assert.False(await loyalty.Set<WalletTransaction>().AsNoTracking()
                .AnyAsync(item => item.PaymentRefundId == refundId));
        }

        using var refundReplay = await admin.PostJsonAsync("/api/payments/refunds",
            new { orderId, amount = canceledAmount, currency = payment.Currency, destination = "Gateway", reason = "OS-117 explicit gateway refund" },
            refundKey);
        await refundReplay.ExpectAsync(HttpStatusCode.OK, "replay the same gateway refund request");
        Assert.Equal(refundId, (await refundReplay.JsonAsync()).GetProperty("id").GetGuid());
        Assert.Single(gateway.RefundCalls);
        Assert.Equal(1, await ScalarAsync<long>(factory.InstanceConnectionString,
            "SELECT COUNT_BIG(*) FROM [Inventory].[CancellationRestockReceipts] WHERE [OperationId] = @operation",
            ("@operation", operationId)));
        var trialBalanceAfterCancellationAndRefund = await ReadTrialBalanceAsync(admin);
        AssertTrialBalanceBalanced(trialBalanceAfterCancellationAndRefund);
        Assert.Equal(trialBalanceAfterSale, trialBalanceAfterCancellationAndRefund);
    }

    private static async Task<TrialBalanceLine[]> ReadTrialBalanceAsync(Session admin)
    {
        using var response = await admin.GetAsync("/api/accounting/trial-balance");
        await response.ExpectAsync(HttpStatusCode.OK, "read the posted accounting trial balance");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.EnumerateArray()
            .Select(item => new TrialBalanceLine(item.GetProperty("accountId").GetGuid(),
                item.GetProperty("code").GetString()!, item.GetProperty("debit").GetDecimal(),
                item.GetProperty("credit").GetDecimal()))
            .ToArray();
    }

    private static void AssertTrialBalanceBalanced(IReadOnlyCollection<TrialBalanceLine> rows) =>
        Assert.Equal(rows.Sum(row => row.Debit), rows.Sum(row => row.Credit));

    private static async Task<Session> LoginAsync(TestApiFactory factory, string email, bool backOffice)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync(backOffice ? "/api/auth/login/backoffice" : "/api/auth/login",
            new { email, password = "Aa@123456" });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return new Session(factory.CreateClient(), body.GetProperty("accessToken").GetString());
    }

    private static async Task AssertFreshLocalDatabaseAsync(TestApiFactory factory)
    {
        var connectionString = new SqlConnectionStringBuilder(factory.InstanceConnectionString)
        {
            InitialCatalog = "master"
        };
        Assert.Contains("(localdb)\\MSSQLLocalDB", connectionString.DataSource,
            StringComparison.OrdinalIgnoreCase);
        await using var connection = new SqlConnection(connectionString.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("SELECT DB_ID(@database)", connection);
        command.Parameters.AddWithValue("@database", factory.InstanceDatabase);
        var databaseId = await command.ExecuteScalarAsync();
        Assert.True(databaseId is null or DBNull,
            $"Refusing to migrate non-fresh LocalDB database '{factory.InstanceDatabase}'.");
    }

    private static async Task<PaymentTransaction> PaymentForTokenAsync(TestApiFactory factory, string token)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<PaymentsDbContext>()
            .Set<PaymentTransaction>().AsNoTracking().SingleAsync(item => item.Token == token);
    }

    private static async Task<T> ScalarAsync<T>(string connectionString, string sql,
        params (string Name, object Value)[] parameters)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        foreach (var (name, parameterValue) in parameters) command.Parameters.AddWithValue(name, parameterValue);
        var scalar = await command.ExecuteScalarAsync();
        return (T)Convert.ChangeType(scalar!, typeof(T));
    }

    private static async Task<int> StatementAsync(string connectionString, string sql,
        params (string Name, object Value)[] parameters)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        return await command.ExecuteNonQueryAsync();
    }

    private sealed class CombinedFlowApiFactory(RecordingGateway gateway)
        : TestApiFactory($"OnlineShopCombinedRefund_{Guid.NewGuid():N}")
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Orders:EnableIdempotentPartialCancellationEndpoint"] = "true"
                }));
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IPaymentGateway>();
                services.AddSingleton<IPaymentGateway>(gateway);
            });
        }

        protected override void Dispose(bool disposing)
        {
            try
            {
                base.Dispose(disposing);
            }
            finally
            {
                if (disposing)
                {
                    var options = new DbContextOptionsBuilder<PaymentsDbContext>()
                        .UseSqlServer(InstanceConnectionString)
                        .Options;
                    using var cleanup = new PaymentsDbContext(options);
                    cleanup.Database.EnsureDeleted();
                }
            }
        }
    }

    private sealed class RecordingGateway : IPaymentGateway
    {
        private readonly ConcurrentQueue<GatewayRefundCall> _refundCalls = new();
        private GatewayStartCall? _lastStart;

        public string Name => "OS-117 recording gateway";
        public GatewayStartCall? LastStart => Volatile.Read(ref _lastStart);
        public IReadOnlyList<GatewayRefundCall> RefundCalls => _refundCalls.ToArray();

        public PaymentRedirect Start(decimal amount, string currency)
        {
            Volatile.Write(ref _lastStart, new GatewayStartCall(amount, currency));
            var token = $"os117-{Guid.NewGuid():N}";
            var signature = $"signature-{token}";
            return new PaymentRedirect(token,
                $"https://gateway.invalid/callback?token={token}&status=success&sig={signature}");
        }

        public bool IsSuccessfulCallback(string? status) =>
            string.Equals(status, "success", StringComparison.OrdinalIgnoreCase);

        public bool VerifySignature(string token, string? signature) =>
            string.Equals(signature, $"signature-{token}", StringComparison.Ordinal);

        public Task<GatewayVerification> VerifyAsync(string token, decimal amount,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new GatewayVerification(true, $"verified:{token}", null));

        public Task<GatewayRefund> RefundAsync(string token, decimal amount,
            CancellationToken cancellationToken = default)
        {
            _refundCalls.Enqueue(new GatewayRefundCall(token, amount));
            return Task.FromResult(GatewayRefund.Success($"refund:{token}"));
        }
    }

    private sealed record GatewayStartCall(decimal Amount, string Currency);
    private sealed record GatewayRefundCall(string Token, decimal Amount);
    private sealed record TrialBalanceLine(Guid AccountId, string Code, decimal Debit, decimal Credit);
}
