using System.Data.Common;
using System.Net.Http.Json;
using System.Reflection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OnlineShop.Integration.Tests.Infrastructure;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Services.Orders.Persistence;
using Xunit;

namespace OnlineShop.Integration.Tests;

public sealed class WorkerConcurrencyTests
{
    [Fact]
    public async Task Concurrent_expiry_sweeps_do_not_duplicate_the_expiration_history_or_stock_release()
    {
        var databaseName = $"OnlineShopExpiryRace_{Guid.NewGuid():N}";
        var barrier = new ExpiryCandidateQueryBarrier();
        string? connectionString = null;

        try
        {
            await AssertDatabaseDoesNotExistAsync(databaseName);
            using (var factory = new ExpiryWorkerApiFactory(databaseName, barrier))
            using (var anonymous = factory.CreateClient())
            {
                connectionString = factory.InstanceConnectionString;
                using var warmup = await anonymous.GetAsync("/api/catalog/categories");
                Assert.True(warmup.IsSuccessStatusCode,
                    $"Test API did not start: {(int)warmup.StatusCode} {await warmup.Content.ReadAsStringAsync()}");

                var backOffice = await LoginAsync(factory, anonymous, "backoffice@onlineshop.local", true);
                var warehouse = await LoginAsync(factory, anonymous, "warehouse@onlineshop.local", true);
                var customer = await LoginAsync(factory, anonymous, "customer@onlineshop.local", false);
                using (backOffice.Client)
                using (warehouse.Client)
                using (customer.Client)
                {
                    var locationId = await TestData.CreateLocationAsync(warehouse);
                    var productId = await TestData.CreateSellableProductAsync(backOffice, warehouse,
                        locationId, price: 120_000, stock: 10);
                    var delivery = await TestData.CreateDeliveryAsync(backOffice, "تهران");
                    var (placed, orderId) = await TestData.PlaceOrderAsync(customer, productId, 1m,
                        delivery.ZoneId, delivery.MethodId);
                    using (placed)
                        await placed.ExpectAsync(System.Net.HttpStatusCode.Created, "place an order for expiry");

                    await using (var scope = factory.Services.CreateAsyncScope())
                    {
                        var orders = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
                        var updated = await orders.Orders
                            .Where(order => order.Id == OrderId.From(orderId))
                            .ExecuteUpdateAsync(setters => setters
                                .SetProperty(order => order.PaymentExpiresAt, (DateTimeOffset?)DateTimeOffset.UtcNow.AddMinutes(-1)));
                        Assert.Equal(1, updated);
                    }

                    barrier.Arm();
                    var firstSweep = SweepAsync(factory.Services);
                    var secondSweep = SweepAsync(factory.Services);
                    try
                    {
                        await barrier.BothCandidatesMaterialized.WaitAsync(TimeSpan.FromSeconds(30));
                    }
                    finally
                    {
                        barrier.Release();
                        await Task.WhenAll(firstSweep, secondSweep).WaitAsync(TimeSpan.FromSeconds(30));
                    }

                    Assert.Equal(2, barrier.PausedCandidateQueries);

                    await using (var scope = factory.Services.CreateAsyncScope())
                    {
                        var orders = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
                        var order = await orders.Orders.AsNoTracking()
                            .SingleAsync(candidate => candidate.Id == OrderId.From(orderId));
                        Assert.Equal(OrderStatus.Expired, order.Status);
                    }

                    Assert.Equal(1L, await CountAsync(connectionString,
                        "SELECT COUNT(*) FROM [Orders].[OrderTimeline] " +
                        "WHERE [OrderId] = @order AND [Kind] = 2 AND [FromStatus] = 2 AND [ToStatus] = 8",
                        orderId));
                    Assert.Equal(1L, await CountAsync(connectionString,
                        "SELECT COUNT(*) FROM [Inventory].[StockReservations] " +
                        "WHERE [OrderId] = @order AND [Status] = 3", orderId));
                    Assert.Equal(0L, await CountAsync(connectionString,
                        "SELECT COUNT(*) FROM [Inventory].[StockReservations] " +
                        "WHERE [OrderId] = @order AND [Status] = 1", orderId));
                }
            }
        }
        finally
        {
            if (connectionString is not null)
                await DropDatabaseIfPresentAsync(connectionString, databaseName);
        }
    }

    private static async Task<Session> LoginAsync(TestApiFactory factory, HttpClient anonymous,
        string email, bool backOffice)
    {
        using var response = await anonymous.PostAsJsonAsync(
            backOffice ? "/api/auth/login/backoffice" : "/api/auth/login",
            new { email, password = "Aa@123456" });
        Assert.True(response.IsSuccessStatusCode,
            $"Login failed for {email}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        using var payload = await response.Content.ReadAsStreamAsync();
        using var json = await System.Text.Json.JsonDocument.ParseAsync(payload);
        var token = json.RootElement.GetProperty("accessToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));
        return new Session(factory.CreateClient(), token);
    }

    private static Task SweepAsync(IServiceProvider services)
    {
        var workerType = typeof(OrdersDbContext).Assembly.GetType(
            "OnlineShop.Services.Orders.Features.Orders.OrderExpiryWorker", throwOnError: true)!;
        var worker = ActivatorUtilities.CreateInstance(services, workerType);
        var sweep = workerType.GetMethod("SweepAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        return (Task)sweep.Invoke(worker, [CancellationToken.None])!;
    }

    private static async Task<long> CountAsync(string connectionString, string sql, Guid orderId)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@order", orderId);
        return Convert.ToInt64(await command.ExecuteScalarAsync());
    }

    private static async Task AssertDatabaseDoesNotExistAsync(string databaseName)
    {
        var connection = new SqlConnectionStringBuilder(TestApiFactory.ConnectionString) { InitialCatalog = "master" };
        await using var sql = new SqlConnection(connection.ConnectionString);
        await sql.OpenAsync();
        await using var command = new SqlCommand("SELECT DB_ID(@database)", sql);
        command.Parameters.AddWithValue("@database", databaseName);
        Assert.True(await command.ExecuteScalarAsync() is null or DBNull,
            $"Refusing to use non-fresh worker test database '{databaseName}'.");
    }

    private static async Task DropDatabaseIfPresentAsync(string connectionString, string databaseName)
    {
        var master = new SqlConnectionStringBuilder(connectionString) { InitialCatalog = "master" };
        await using var sql = new SqlConnection(master.ConnectionString);
        await sql.OpenAsync();
        await using var exists = new SqlCommand("SELECT DB_ID(@database)", sql);
        exists.Parameters.AddWithValue("@database", databaseName);
        if (await exists.ExecuteScalarAsync() is null or DBNull) return;

        await using var drop = new SqlCommand($"ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{databaseName}]", sql);
        await drop.ExecuteNonQueryAsync();
    }

    private sealed class ExpiryWorkerApiFactory(string databaseName, ExpiryCandidateQueryBarrier barrier)
        : TestApiFactory(databaseName)
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services =>
            {
                services.AddDbContext<OrdersDbContext>(options => options.AddInterceptors(barrier));
                var worker = services.FirstOrDefault(descriptor => descriptor.ServiceType == typeof(IHostedService)
                    && descriptor.ImplementationType?.FullName ==
                    "OnlineShop.Services.Orders.Features.Orders.OrderExpiryWorker");
                Assert.NotNull(worker);
                services.Remove(worker!);
            });
        }
    }

    private sealed class ExpiryCandidateQueryBarrier : DbCommandInterceptor
    {
        private readonly TaskCompletionSource _bothCandidatesMaterialized =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly ManualResetEventSlim _release = new(false);
        private int _armed;
        private int _pausedCandidateQueries;

        public int PausedCandidateQueries => Volatile.Read(ref _pausedCandidateQueries);
        public Task BothCandidatesMaterialized => _bothCandidatesMaterialized.Task;

        public void Arm() => Volatile.Write(ref _armed, 1);
        public void Release() => _release.Set();

        public override InterceptionResult DataReaderDisposing(DbCommand command,
            DataReaderDisposingEventData eventData, InterceptionResult result)
        {
            if (Volatile.Read(ref _armed) == 1
                && command.CommandText.Contains("[PaymentExpiresAt]", StringComparison.OrdinalIgnoreCase)
                && command.CommandText.Contains("TOP(@p)", StringComparison.OrdinalIgnoreCase))
            {
                var count = Interlocked.Increment(ref _pausedCandidateQueries);
                if (count == 2) _bothCandidatesMaterialized.TrySetResult();
                if (count <= 2 && !_release.Wait(TimeSpan.FromSeconds(30)))
                    throw new TimeoutException("The test did not release the order-expiry candidate barrier.");
            }

            return result;
        }
    }
}
