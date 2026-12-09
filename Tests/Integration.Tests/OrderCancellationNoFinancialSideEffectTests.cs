using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Integration.Tests.Infrastructure;
using OnlineShop.Services.Loyalty.Domain.LoyaltyClub;
using OnlineShop.Services.Loyalty.Domain.Wallets;
using OnlineShop.Services.Loyalty.Persistence;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Services.Orders.Persistence;
using OnlineShop.Services.Payments.Domain.Refunds;
using OnlineShop.Services.Payments.Persistence;
using Xunit;

namespace OnlineShop.Integration.Tests;

public sealed class OrderCancellationNoFinancialSideEffectTests
{
    [LocalDbMigrationFact]
    public async Task Cancellation_of_a_paid_order_does_not_create_financial_records()
    {
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_SQL")));
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_DB")));

        var database = $"OnlineShopTests_{Guid.NewGuid():N}";
        using var baseFactory = new TestApiFactory(database);
        await AssertFreshLocalDatabaseAsync(baseFactory.InstanceConnectionString, database);
        using var factory = baseFactory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Orders:EnableIdempotentPartialCancellationEndpoint"] = "true"
                })));

        using var anonymous = factory.CreateClient();
        using var warmup = await anonymous.GetAsync("/api/catalog/categories");
        Assert.True(warmup.IsSuccessStatusCode,
            $"Test API did not start: {(int)warmup.StatusCode} {await warmup.Content.ReadAsStringAsync()}");

        using var login = await anonymous.PostAsJsonAsync("/api/auth/login/backoffice",
            new { email = "backoffice@onlineshop.local", password = "Aa@123456" });
        Assert.True(login.IsSuccessStatusCode,
            $"BackOffice login failed: {(int)login.StatusCode} {await login.Content.ReadAsStringAsync()}");
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("accessToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));

        using var backOffice = factory.CreateClient();
        backOffice.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var seededOrder = await CreatePaidProcessingOrderAsync(factory.Services);
        var before = await ReadFinancialRecordCountsAsync(factory.Services);

        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"/api/v2/orders/{seededOrder.OrderId:D}/cancel-lines")
        {
            Content = JsonContent.Create(new
            {
                lines = new[] { new { orderLineId = seededOrder.OrderLineId, quantity = 1m } },
                reason = "Full cancellation financial-boundary test"
            })
        };
        request.Headers.TryAddWithoutValidation("Idempotency-Key", Guid.NewGuid().ToString("D"));

        using var response = await backOffice.SendAsync(request);
        Assert.True(response.StatusCode is HttpStatusCode.OK or HttpStatusCode.Accepted or HttpStatusCode.Conflict,
            $"Cancellation endpoint returned {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("cancellationApplied").GetBoolean());

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var orders = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
            var order = await orders.Orders.AsNoTracking().Include(item => item.Lines)
                .SingleAsync(item => item.Id == OrderId.From(seededOrder.OrderId));
            Assert.Equal(1m, Assert.Single(order.Lines).CanceledQuantity);
        }

        var after = await ReadFinancialRecordCountsAsync(factory.Services);
        Assert.Equal(before.Refunds, after.Refunds);
        Assert.Equal(before.WalletTransactions, after.WalletTransactions);
        Assert.Equal(before.LoyaltyTransactions, after.LoyaltyTransactions);
    }

    private static async Task<SeededOrder> CreatePaidProcessingOrderAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var orders = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var productId = Guid.NewGuid();
        var order = Order.Create("Cancellation financial-boundary test order");
        order.AddLine(CatalogProductId.From(productId), $"Test product {productId:N}", 300m, 1m);
        order.BeginPayment(DateTimeOffset.UtcNow.AddMinutes(20));
        order.MarkPaid("test-payment");
        order.ChangeStatus(OrderStatus.Processing, "test-operator");
        orders.Orders.Add(order);
        await orders.SaveChangesAsync();
        return new SeededOrder(order.Id.Value, order.Lines.Single().Id.Value);
    }

    private static async Task<FinancialRecordCounts> ReadFinancialRecordCountsAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var payments = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var loyalty = scope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
        return new FinancialRecordCounts(
            await payments.Set<Refund>().CountAsync(),
            await loyalty.Set<WalletTransaction>().CountAsync(),
            await loyalty.Set<LoyaltyTransaction>().CountAsync());
    }

    private static async Task AssertFreshLocalDatabaseAsync(string connectionString, string database)
    {
        var masterConnection = new SqlConnectionStringBuilder(connectionString) { InitialCatalog = "master" };
        await using var connection = new SqlConnection(masterConnection.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("SELECT DB_ID(@database)", connection);
        command.Parameters.AddWithValue("@database", database);
        var databaseId = await command.ExecuteScalarAsync();
        Assert.True(databaseId is null or DBNull, $"Refusing to migrate non-fresh LocalDB database '{database}'.");
    }

    private sealed record SeededOrder(Guid OrderId, Guid OrderLineId);
    private sealed record FinancialRecordCounts(int Refunds, int WalletTransactions, int LoyaltyTransactions);
}
