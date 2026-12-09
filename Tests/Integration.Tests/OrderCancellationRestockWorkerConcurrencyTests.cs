using System.Data.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OnlineShop.Integration.Tests.Infrastructure;
using OnlineShop.Services.Orders;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Services.Orders.Features.Orders;
using OnlineShop.Services.Orders.Features.Orders.Commands.CancelOrderLines;
using OnlineShop.Services.Orders.Persistence;
using OnlineShop.Shared;
using OnlineShop.Shared.Contracts;
using Xunit;

namespace OnlineShop.Integration.Tests;

public sealed class OrderCancellationRestockWorkerConcurrencyTests
{
    [LocalDbMigrationFact]
    public async Task C1_two_workers_claim_one_pending_operation_once()
    {
        var databaseName = $"OnlineShopWorkerConcurrency_{Guid.NewGuid():N}";
        using var parentFactory = new TestApiFactory(databaseName);
        var connectionString = parentFactory.InstanceConnectionString;
        await AssertFreshLocalDatabaseAsync(connectionString, databaseName);
        var queryBarrier = new CandidateQueryBarrier();
        var restockCounter = new RestockCallCounter();

        try
        {
            using var factory = CreateInstrumentedFactory(parentFactory, queryBarrier, restockCounter);
            using var host = factory.CreateClient();
            var productId = Guid.NewGuid();
            await SeedLocationAndProductsAsync(connectionString, [productId]);
            var operationId = await CreatePendingCancellationAsync(factory.Services, productId);

            queryBarrier.Arm();
            var run1 = DispatchWorkerAsync(factory.Services, DateTimeOffset.UtcNow.AddSeconds(2));
            var run2 = DispatchWorkerAsync(factory.Services, DateTimeOffset.UtcNow.AddSeconds(2));
            try
            {
                await queryBarrier.BothCandidateQueries.WaitAsync(TimeSpan.FromSeconds(30));
            }
            finally
            {
                queryBarrier.Release();
            }
            await Task.WhenAll(run1, run2).WaitAsync(TimeSpan.FromSeconds(30));

            var operation = await ReadOperationAsync(factory.Services, operationId);
            Assert.Equal(2, queryBarrier.PausedCandidateQueries);
            Assert.Equal(1, restockCounter.Calls);
            Assert.Equal(1, operation.AttemptCount);
            Assert.NotNull(operation.InventoryRestockConfirmedAt);
            Assert.Equal(1L, await CountInventoryReceiptsAsync(connectionString, operationId));
            Assert.Equal(1m, await SumInventoryRestockAsync(connectionString, operationId));
        }
        finally
        {
            await DropDatabaseAsync(connectionString, databaseName);
        }
    }

    [LocalDbMigrationFact]
    public async Task C2_two_workers_deliver_distinct_operations_without_lost_work()
    {
        var databaseName = $"OnlineShopWorkerConcurrency_{Guid.NewGuid():N}";
        using var parentFactory = new TestApiFactory(databaseName);
        var connectionString = parentFactory.InstanceConnectionString;
        await AssertFreshLocalDatabaseAsync(connectionString, databaseName);
        var queryBarrier = new CandidateQueryBarrier();
        var restockCounter = new RestockCallCounter();

        try
        {
            using var factory = CreateInstrumentedFactory(parentFactory, queryBarrier, restockCounter);
            using var host = factory.CreateClient();
            var productIds = new[] { Guid.NewGuid(), Guid.NewGuid() };
            await SeedLocationAndProductsAsync(connectionString, productIds);
            var operationIds = new[]
            {
                await CreatePendingCancellationAsync(factory.Services, productIds[0]),
                await CreatePendingCancellationAsync(factory.Services, productIds[1])
            };

            queryBarrier.Arm();
            var run1 = DispatchWorkerAsync(factory.Services, DateTimeOffset.UtcNow.AddSeconds(2));
            var run2 = DispatchWorkerAsync(factory.Services, DateTimeOffset.UtcNow.AddSeconds(2));
            try
            {
                await queryBarrier.BothCandidateQueries.WaitAsync(TimeSpan.FromSeconds(30));
            }
            finally
            {
                queryBarrier.Release();
            }
            await Task.WhenAll(run1, run2).WaitAsync(TimeSpan.FromSeconds(30));

            var operations = await Task.WhenAll(operationIds.Select(id => ReadOperationAsync(factory.Services, id)));
            Assert.Equal(2, queryBarrier.PausedCandidateQueries);
            Assert.Equal(2, restockCounter.Calls);
            Assert.All(operations, operation =>
            {
                Assert.Equal(1, operation.AttemptCount);
                Assert.NotNull(operation.InventoryRestockConfirmedAt);
            });
            foreach (var operationId in operationIds)
            {
                Assert.Equal(1L, await CountInventoryReceiptsAsync(connectionString, operationId));
                Assert.Equal(1m, await SumInventoryRestockAsync(connectionString, operationId));
            }
        }
        finally
        {
            await DropDatabaseAsync(connectionString, databaseName);
        }
    }

    private static WebApplicationFactory<Program> CreateInstrumentedFactory(TestApiFactory parentFactory,
        CandidateQueryBarrier queryBarrier, RestockCallCounter restockCounter) =>
        parentFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddDbContext<OrdersDbContext>(options => options.AddInterceptors(queryBarrier));
            ReplaceRestockServiceWithCounter(services, restockCounter);
            services.Configure<OrdersOptions>(options => options.CancellationRestockWorker.Enabled = false);
        }));

    private static void ReplaceRestockServiceWithCounter(IServiceCollection services, RestockCallCounter counter)
    {
        var registered = services.Last(descriptor => descriptor.ServiceType == typeof(ICancellationRestockService));
        services.RemoveAll<ICancellationRestockService>();
        services.AddScoped<ICancellationRestockService>(provider =>
        {
            var inner = (ICancellationRestockService)(registered.ImplementationFactory?.Invoke(provider)
                ?? (registered.ImplementationType is { } type
                    ? ActivatorUtilities.CreateInstance(provider, type)
                    : registered.ImplementationInstance!));
            return new CountingRestockService(inner, counter);
        });
    }

    private static async Task DispatchWorkerAsync(IServiceProvider services, DateTimeOffset now)
    {
        var settings = new CancellationRestockWorkerSettings
        {
            Enabled = true,
            Interval = TimeSpan.FromMinutes(1),
            MinAge = TimeSpan.Zero,
            BatchSize = 50,
            BaseBackoff = TimeSpan.FromSeconds(10),
            MaxBackoff = TimeSpan.FromMinutes(30)
        };
        var worker = new OrderCancellationRestockWorker(
            services.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new OrdersOptions { CancellationRestockWorker = settings }),
            services.GetRequiredService<ILoggerFactory>().CreateLogger<OrderCancellationRestockWorker>(),
            new FixedClock(now));
        await worker.DispatchPendingOnceAsync(CancellationToken.None);
    }

    private static async Task<Guid> CreatePendingCancellationAsync(IServiceProvider services, Guid productId)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var order = Order.Create("Worker concurrency test order");
        order.AddLine(CatalogProductId.From(productId), $"Product {productId:N}", 300m, 2m);
        order.BeginPayment(DateTimeOffset.UtcNow.AddMinutes(20));
        order.MarkPaid("worker-concurrency-test");
        order.ChangeStatus(OrderStatus.Processing, "worker-concurrency-test");
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        var options = scope.ServiceProvider.GetRequiredService<DbContextOptions<OrdersDbContext>>();
        var handler = new CancelOrderLinesCommandHandler(options);
        var result = await handler.HandleAsync(new CancelOrderLinesCommand(order.Id.Value, Guid.NewGuid(),
            [new CancelOrderLineCommand(order.Lines.Single().Id.Value, 1m)], "worker concurrency test",
            "worker-concurrency-test", Guid.Parse("33333333-3333-4333-8333-333333333333")));
        return Assert.IsType<Guid>(result.OperationId);
    }

    private static async Task SeedLocationAndProductsAsync(string connectionString, IReadOnlyCollection<Guid> productIds)
    {
        var locationId = Guid.NewGuid();
        await ExecuteSqlAsync(connectionString, """
            INSERT INTO [Inventory].[StockLocations] ([Id], [Name], [Kind], [Address], [IsActive])
            VALUES (@location, N'Worker concurrency test location', 3, NULL, 1);
            """, ("@location", locationId));
        foreach (var productId in productIds)
            await ExecuteSqlAsync(connectionString, """
                INSERT INTO [Inventory].[StockLedgerEntries]
                    ([Id], [ProductId], [LocationId], [Quantity], [IsInbound], [Kind], [OccurredAt], [Reference])
                VALUES (@entry, @product, @location, 10, 1, 5, SYSDATETIMEOFFSET(), N'Worker concurrency seed');
                """, ("@entry", Guid.NewGuid()), ("@product", productId), ("@location", locationId));
    }

    private static async Task<OperationState> ReadOperationAsync(IServiceProvider services, Guid operationId)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        return await db.Set<OrderCancellationOperation>().AsNoTracking()
            .Where(operation => operation.OperationId == operationId)
            .Select(operation => new OperationState(operation.AttemptCount,
                operation.InventoryRestockConfirmedAt))
            .SingleAsync();
    }

    private static Task<long> CountInventoryReceiptsAsync(string connectionString, Guid operationId) =>
        ScalarAsync<long>(connectionString,
            "SELECT COUNT(*) FROM [Inventory].[CancellationRestockReceipts] WHERE [OperationId] = @operation",
            ("@operation", operationId));

    private static Task<decimal> SumInventoryRestockAsync(string connectionString, Guid operationId) =>
        ScalarAsync<decimal>(connectionString,
            "SELECT COALESCE(SUM([Quantity]), 0) FROM [Inventory].[StockLedgerEntries] WHERE [Reference] = @reference AND [Kind] = 6",
            ("@reference", $"Cancellation {operationId:N}"));

    private static async Task ExecuteSqlAsync(string connectionString, string sql,
        params (string Name, object Value)[] parameters)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<T> ScalarAsync<T>(string connectionString, string sql,
        params (string Name, object Value)[] parameters)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        return (T)Convert.ChangeType(await command.ExecuteScalarAsync()!, typeof(T))!;
    }

    private static async Task AssertFreshLocalDatabaseAsync(string connectionString, string databaseName)
    {
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_SQL")));
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_DB")));
        var master = new SqlConnectionStringBuilder(connectionString) { InitialCatalog = "master" };
        Assert.Contains("(localdb)\\MSSQLLocalDB", master.DataSource, StringComparison.OrdinalIgnoreCase);
        await using var connection = new SqlConnection(master.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("SELECT DB_ID(@database)", connection);
        command.Parameters.AddWithValue("@database", databaseName);
        var databaseId = await command.ExecuteScalarAsync();
        Assert.True(databaseId is null or DBNull,
            $"Refusing to use a non-fresh LocalDB database '{databaseName}'.");
    }

    private static async Task DropDatabaseAsync(string connectionString, string databaseName)
    {
        var master = new SqlConnectionStringBuilder(connectionString) { InitialCatalog = "master" };
        await using var connection = new SqlConnection(master.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(
            $"ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{databaseName}]",
            connection);
        await command.ExecuteNonQueryAsync();
    }

    private sealed class CandidateQueryBarrier : DbCommandInterceptor
    {
        private readonly TaskCompletionSource _bothCandidateQueries =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _armed;
        private int _pausedCandidateQueries;

        internal Task BothCandidateQueries => _bothCandidateQueries.Task;
        internal int PausedCandidateQueries => Volatile.Read(ref _pausedCandidateQueries);
        internal void Arm() => Volatile.Write(ref _armed, 1);
        internal void Release() => _release.TrySetResult();

        public override async ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command,
            CommandExecutedEventData eventData, DbDataReader result,
            CancellationToken cancellationToken = default)
        {
            if (Volatile.Read(ref _armed) == 1 && IsCandidateQuery(command.CommandText))
            {
                if (Interlocked.Increment(ref _pausedCandidateQueries) == 2)
                    _bothCandidateQueries.TrySetResult();
                await _release.Task.WaitAsync(cancellationToken);
            }
            return result;
        }

        private static bool IsCandidateQuery(string commandText)
        {
            var normalized = string.Join(' ', commandText.Split((char[]?)null,
                StringSplitOptions.RemoveEmptyEntries));
            return normalized.StartsWith("SELECT TOP", StringComparison.OrdinalIgnoreCase)
                   && normalized.Contains("[o].[OperationId]", StringComparison.OrdinalIgnoreCase)
                   && normalized.Contains("[o].[InventoryRestockConfirmedAt]", StringComparison.OrdinalIgnoreCase)
                   && normalized.Contains("[o].[BlockedAt]", StringComparison.OrdinalIgnoreCase)
                   && normalized.Contains("[o].[NextAttemptAt]", StringComparison.OrdinalIgnoreCase)
                   && normalized.Contains("ORDER BY [o].[CreatedAt]", StringComparison.OrdinalIgnoreCase);
        }
    }

    private sealed class RestockCallCounter
    {
        private int _calls;
        internal int Calls => Volatile.Read(ref _calls);
        internal void Increment() => Interlocked.Increment(ref _calls);
    }

    private sealed class CountingRestockService(ICancellationRestockService inner, RestockCallCounter counter)
        : ICancellationRestockService
    {
        public Task<CancellationRestockResult> RegisterAsync(Guid operationId,
            IReadOnlyCollection<RestockLine> lines, string reason, CancellationToken cancellationToken = default)
        {
            counter.Increment();
            return inner.RegisterAsync(operationId, lines, reason, cancellationToken);
        }
    }

    private sealed class FixedClock(DateTimeOffset now) : IClock
    {
        public DateTimeOffset UtcNow { get; } = now;
    }

    private sealed record OperationState(int AttemptCount, DateTimeOffset? InventoryRestockConfirmedAt);
}
