using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Integration.Tests.Infrastructure;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Services.Orders.Persistence;
using Xunit;

namespace OnlineShop.Integration.Tests;

public sealed class OrderExpiryIntegrationTests
{
    [LocalDbMigrationFact]
    public async Task Expired_pending_payment_order_is_expired_and_its_inventory_reservation_is_released()
    {
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_SQL")));
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_DB")));

        var database = $"OnlineShopExpiry_{Guid.NewGuid():N}";
        var connection = new SqlConnectionStringBuilder(TestApiFactory.ConnectionString);
        Assert.Contains("(localdb)\\MSSQLLocalDB", connection.DataSource, StringComparison.OrdinalIgnoreCase);
        connection.InitialCatalog = database;
        await AssertFreshLocalDatabaseAsync(connection.ConnectionString, database);

        try
        {
            using (var factory = new TestApiFactory(database))
            {
                using var anonymous = factory.CreateClient();
                using var warmup = await anonymous.GetAsync("/api/catalog/categories");
                Assert.True(warmup.IsSuccessStatusCode,
                    $"Test API did not start: {(int)warmup.StatusCode} {await warmup.Content.ReadAsStringAsync()}");

                var backOfficeToken = await LoginAsync(anonymous, "backoffice@onlineshop.local", backOfficeEndpoint: true);
                var warehouseToken = await LoginAsync(anonymous, "warehouse@onlineshop.local", backOfficeEndpoint: true);
                var customerToken = await LoginAsync(anonymous, "customer@onlineshop.local", backOfficeEndpoint: false);
                using var backOfficeClient = factory.CreateClient();
                using var warehouseClient = factory.CreateClient();
                using var customerClient = factory.CreateClient();
                var backOffice = new Session(backOfficeClient, backOfficeToken);
                var warehouse = new Session(warehouseClient, warehouseToken);
                var customer = new Session(customerClient, customerToken);

                var locationId = await TestData.CreateLocationAsync(warehouse);
                var productId = await TestData.CreateSellableProductAsync(backOffice, warehouse, locationId,
                    price: 120_000, stock: 10);
                var delivery = await TestData.CreateDeliveryAsync(backOffice, "تهران");
                var placed = await TestData.PlaceOrderAsync(customer, productId, 1m,
                    delivery.ZoneId, delivery.MethodId);
                using var placedResponse = placed.Response;
                await placedResponse.ExpectAsync(HttpStatusCode.Created, "place a pending-payment order");
                Assert.Equal(1L, await CountReservationRowsAsync(connection.ConnectionString, placed.OrderId,
                    status: 1));

                var expiredAt = DateTimeOffset.UtcNow.AddMinutes(-1);
                await using (var scope = factory.Services.CreateAsyncScope())
                {
                    var orders = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
                    var updated = await orders.Orders
                        .Where(order => order.Id == OrderId.From(placed.OrderId))
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(order => order.PaymentExpiresAt, (DateTimeOffset?)expiredAt));
                    Assert.Equal(1, updated);
                }

                var workerType = typeof(OrdersDbContext).Assembly.GetType(
                    "OnlineShop.Services.Orders.Features.Orders.OrderExpiryWorker");
                Assert.NotNull(workerType);
                var worker = ActivatorUtilities.CreateInstance(factory.Services, workerType!);
                var sweep = workerType!.GetMethod("SweepAsync",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.NotNull(sweep);
                var task = Assert.IsAssignableFrom<Task>(sweep!.Invoke(worker, [CancellationToken.None]));
                await task.WaitAsync(TimeSpan.FromSeconds(30));

                await using (var scope = factory.Services.CreateAsyncScope())
                {
                    var orders = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
                    var order = await orders.Orders.AsNoTracking()
                        .SingleAsync(candidate => candidate.Id == OrderId.From(placed.OrderId));
                    Assert.Equal(OrderStatus.Expired, order.Status);
                }

                Assert.Equal(1L, await CountReservationRowsAsync(connection.ConnectionString, placed.OrderId,
                    status: 3));
                Assert.Equal(0L, await CountReservationRowsAsync(connection.ConnectionString, placed.OrderId,
                    status: 1));
            }
        }
        finally
        {
            var options = new DbContextOptionsBuilder<OrdersDbContext>()
                .UseSqlServer(connection.ConnectionString)
                .Options;
            await using var cleanup = new OrdersDbContext(options);
            await cleanup.Database.EnsureDeletedAsync();
        }
    }

    private static async Task<string> LoginAsync(HttpClient client, string email, bool backOfficeEndpoint)
    {
        using var response = await client.PostAsJsonAsync(
            backOfficeEndpoint ? "/api/auth/login/backoffice" : "/api/auth/login",
            new { email, password = "Aa@123456" });
        Assert.True(response.IsSuccessStatusCode,
            $"Login failed for {email}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var accessToken = payload.GetProperty("accessToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(accessToken));
        return accessToken!;
    }

    private static async Task<long> CountReservationRowsAsync(string connectionString, Guid orderId, int status)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(
            "SELECT COUNT(*) FROM [Inventory].[StockReservations] WHERE [OrderId] = @order AND [Status] = @status",
            connection);
        command.Parameters.AddWithValue("@order", orderId);
        command.Parameters.AddWithValue("@status", status);
        return Convert.ToInt64(await command.ExecuteScalarAsync());
    }

    private static async Task AssertFreshLocalDatabaseAsync(string connectionString, string database)
    {
        var masterConnection = new SqlConnectionStringBuilder(connectionString) { InitialCatalog = "master" };
        await using var connection = new SqlConnection(masterConnection.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("SELECT DB_ID(@database)", connection);
        command.Parameters.AddWithValue("@database", database);
        var databaseId = await command.ExecuteScalarAsync();
        Assert.True(databaseId is null or DBNull,
            $"Refusing to migrate non-fresh LocalDB database '{database}'.");
    }
}
