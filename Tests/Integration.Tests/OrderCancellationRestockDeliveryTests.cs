using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using System.Text.Json;
using OnlineShop.Integration.Tests.Infrastructure;
using OnlineShop.Services.Orders;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Entities;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Services.Orders.Features.Orders.Commands.CancelOrderLines;
using OnlineShop.Services.Orders.Persistence;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared;
using Xunit;

namespace OnlineShop.Integration.Tests;

public sealed class OrderCancellationRestockDeliveryTests
{
    private string _connectionString = string.Empty;
    private string _database = string.Empty;

    [LocalDbMigrationFact]
    public async Task Lost_inventory_response_retries_same_operation_and_does_not_double_restock()
    {
        using var factory = CreateFreshLocalDbFactory();
        await AssertFreshLocalDatabaseAsync();
        using var host = factory.CreateClient();

        var locationId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        await SeedLocationAndProductAsync(locationId, productId);
        var order = await CreateProcessingOrderAsync(factory, productId, 3m);
        var firstKey = Guid.NewGuid();
        var firstCancellation = await CancelAsync(factory, order.OrderId, firstKey, order.LineId, 1m);
        var operationId = Assert.IsType<Guid>(firstCancellation.OperationId);

        await using var callerScope = factory.Services.CreateAsyncScope();
        var dropResponse = new DropResponseAfterCommitRestockService(
            callerScope.ServiceProvider.GetRequiredService<ICancellationRestockService>());
        var options = callerScope.ServiceProvider.GetRequiredService<DbContextOptions<OrdersDbContext>>();
        var firstDeliveryTask = new DeliverOrderCancellationRestockHandler(options, dropResponse)
            .HandleAsync(operationId);

        await dropResponse.InventoryCommitted.WaitAsync(TimeSpan.FromSeconds(30));
        var lostAttempt = Assert.IsType<RestockCall>(dropResponse.LastCall);
        Assert.Equal(operationId, lostAttempt.OperationId);
        Assert.Equal("order-partial-cancel", lostAttempt.Reason);
        Assert.Equal([new RestockLine(productId, 1m)], lostAttempt.Lines);
        var beforeRetry = await ReadOrderAsync(factory, order.OrderId);
        Assert.Equal(1m, beforeRetry.CanceledQuantity);
        Assert.Equal(1, beforeRetry.LineCancellationEvents);
        Assert.Null(Assert.Single(beforeRetry.Operations).InventoryRestockConfirmedAt);
        Assert.Equal(1L, await CountInventoryReceiptsAsync(operationId));
        Assert.Equal(1m, await SumInventoryRestockAsync(operationId));

        await using var retryScope = factory.Services.CreateAsyncScope();
        var retryRecorder = new RecordingRestockService(
            retryScope.ServiceProvider.GetRequiredService<ICancellationRestockService>());
        var retryHandler = new DeliverOrderCancellationRestockHandler(
            retryScope.ServiceProvider.GetRequiredService<DbContextOptions<OrdersDbContext>>(), retryRecorder);
        var retry = await retryHandler.HandleAsync(operationId);
        Assert.Equal(OrderCancellationRestockDeliveryStatus.Confirmed, retry.Status);
        var retryCall = Assert.IsType<RestockCall>(retryRecorder.LastCall);
        Assert.Equal(operationId, retryCall.OperationId);
        Assert.Equal("order-partial-cancel", retryCall.Reason);
        Assert.Equal([new RestockLine(productId, 1m)], retryCall.Lines);
        var afterRetry = await ReadOrderAsync(factory, order.OrderId);
        Assert.NotNull(Assert.Single(afterRetry.Operations).InventoryRestockConfirmedAt);
        Assert.Equal(1L, await CountInventoryReceiptsAsync(operationId));
        Assert.Equal(1m, await SumInventoryRestockAsync(operationId));

        await using (var alreadyConfirmedScope = factory.Services.CreateAsyncScope())
        {
            var countingService = new CountingRestockService(
                alreadyConfirmedScope.ServiceProvider.GetRequiredService<ICancellationRestockService>());
            var alreadyConfirmedHandler = new DeliverOrderCancellationRestockHandler(
                alreadyConfirmedScope.ServiceProvider.GetRequiredService<DbContextOptions<OrdersDbContext>>(),
                countingService);
            var alreadyConfirmed = await alreadyConfirmedHandler.HandleAsync(operationId);
            Assert.Equal(OrderCancellationRestockDeliveryStatus.AlreadyConfirmed, alreadyConfirmed.Status);
            Assert.Equal(0, countingService.Calls);
        }

        dropResponse.ReleaseFailure();
        await Assert.ThrowsAsync<IOException>(() => firstDeliveryTask);
        var afterLateFailure = await ReadOrderAsync(factory, order.OrderId);
        Assert.NotNull(Assert.Single(afterLateFailure.Operations).InventoryRestockConfirmedAt);
        Assert.Equal(1m, afterLateFailure.CanceledQuantity);
        Assert.Equal(1, afterLateFailure.LineCancellationEvents);
        Assert.Equal(1L, await CountInventoryReceiptsAsync(operationId));
        Assert.Equal(1m, await SumInventoryRestockAsync(operationId));

        var secondKey = Guid.NewGuid();
        var secondCancellation = await CancelAsync(factory, order.OrderId, secondKey, order.LineId, 1m);
        var secondOperationId = Assert.IsType<Guid>(secondCancellation.OperationId);
        Assert.NotEqual(operationId, secondOperationId);
        var secondDelivery = await DeliverAsync(factory, secondOperationId);
        Assert.Equal(OrderCancellationRestockDeliveryStatus.Confirmed, secondDelivery.Status);

        var final = await ReadOrderAsync(factory, order.OrderId);
        Assert.Equal(2m, final.CanceledQuantity);
        Assert.Equal(2, final.LineCancellationEvents);
        Assert.Equal(2, final.Operations.Count);
        Assert.All(final.Operations, item => Assert.NotNull(item.InventoryRestockConfirmedAt));
        Assert.All(final.Operations, item => Assert.Equal(1m, Assert.Single(item.RestockLines)));
        Assert.Equal(1L, await CountInventoryReceiptsAsync(operationId));
        Assert.Equal(1L, await CountInventoryReceiptsAsync(secondOperationId));
        Assert.Equal(2m, await SumInventoryRestockForProductAsync(productId));
    }

    [LocalDbMigrationFact]
    public async Task Missing_location_is_retryable_with_the_same_operation_id()
    {
        using var factory = CreateFreshLocalDbFactory();
        await AssertFreshLocalDatabaseAsync();
        using var host = factory.CreateClient();

        var productId = Guid.NewGuid();
        var order = await CreateProcessingOrderAsync(factory, productId, 3m);
        var cancellation = await CancelAsync(factory, order.OrderId, Guid.NewGuid(), order.LineId, 1m);
        var operationId = Assert.IsType<Guid>(cancellation.OperationId);

        var missingLocation = await DeliverAsync(factory, operationId);
        Assert.Equal(OrderCancellationRestockDeliveryStatus.Retryable, missingLocation.Status);
        Assert.Null(Assert.Single((await ReadOrderAsync(factory, order.OrderId)).Operations)
            .InventoryRestockConfirmedAt);
        Assert.Equal(0L, await CountInventoryReceiptsAsync(operationId));
        Assert.Equal(0m, await SumInventoryRestockAsync(operationId));

        await SeedLocationAndProductAsync(Guid.NewGuid(), productId);
        var retry = await DeliverAsync(factory, operationId);
        Assert.Equal(operationId, retry.OperationId);
        Assert.Equal(OrderCancellationRestockDeliveryStatus.Confirmed, retry.Status);
        Assert.NotNull(Assert.Single((await ReadOrderAsync(factory, order.OrderId)).Operations)
            .InventoryRestockConfirmedAt);
        Assert.Equal(1L, await CountInventoryReceiptsAsync(operationId));
        Assert.Equal(1m, await SumInventoryRestockAsync(operationId));
    }

    [LocalDbMigrationFact]
    public async Task Conflicting_inventory_receipt_is_blocked_and_not_acknowledged()
    {
        using var factory = CreateFreshLocalDbFactory();
        await AssertFreshLocalDatabaseAsync();
        using var host = factory.CreateClient();

        var productId = Guid.NewGuid();
        await SeedLocationAndProductAsync(Guid.NewGuid(), productId);
        var order = await CreateProcessingOrderAsync(factory, productId, 3m);
        var cancellation = await CancelAsync(factory, order.OrderId, Guid.NewGuid(), order.LineId, 1m);
        var operationId = Assert.IsType<Guid>(cancellation.OperationId);

        var conflictingReceipt = await RegisterRestockAsync(factory, operationId,
            [new RestockLine(productId, 2m)], "order-partial-cancel");
        Assert.Equal(CancellationRestockStatus.Registered, conflictingReceipt.Status);
        Assert.Equal(2m, await SumInventoryRestockAsync(operationId));

        var delivery = await DeliverAsync(factory, operationId);
        Assert.Equal(OrderCancellationRestockDeliveryStatus.Blocked, delivery.Status);
        var orderState = await ReadOrderAsync(factory, order.OrderId);
        Assert.Null(Assert.Single(orderState.Operations).InventoryRestockConfirmedAt);
        Assert.Equal(1m, orderState.CanceledQuantity);
        Assert.Equal(1, orderState.LineCancellationEvents);
        Assert.Equal(1L, await CountInventoryReceiptsAsync(operationId));
        Assert.Equal(2m, await SumInventoryRestockAsync(operationId));

        var mismatchedCancellation = await CancelAsync(factory, order.OrderId, Guid.NewGuid(), order.LineId, 1m);
        var mismatchedOperationId = Assert.IsType<Guid>(mismatchedCancellation.OperationId);
        var mismatchedDelivery = await DeliverAsync(factory, mismatchedOperationId,
            new MismatchedRestockResponseService());
        Assert.Equal(OrderCancellationRestockDeliveryStatus.Blocked, mismatchedDelivery.Status);
        var afterMismatch = await ReadOrderAsync(factory, order.OrderId);
        Assert.Null(afterMismatch.Operations.Single(item => item.OperationId == mismatchedOperationId)
            .InventoryRestockConfirmedAt);
        Assert.Equal(0L, await CountInventoryReceiptsAsync(mismatchedOperationId));
    }

    [LocalDbMigrationFact]
    public async Task Worker_delivers_pending_restock_without_client_replay()
    {
        using var factory = CreateFreshLocalDbFactory();
        using var host = factory.CreateClient();
        var productId = Guid.NewGuid();
        await SeedLocationAndProductAsync(Guid.NewGuid(), productId);
        var order = await CreateProcessingOrderAsync(factory, productId, 3m);
        var cancellation = await CancelAsync(factory, order.OrderId, Guid.NewGuid(), order.LineId, 1m);
        var operationId = Assert.IsType<Guid>(cancellation.OperationId);

        await DispatchWorkerOnceAsync(factory, enabled: true, minimumAge: TimeSpan.Zero);

        var operation = Assert.Single((await ReadWorkerOperationsAsync(factory, order.OrderId)));
        Assert.Equal(operationId, operation.OperationId);
        Assert.NotNull(operation.InventoryRestockConfirmedAt);
        Assert.Equal(1, operation.AttemptCount);
        Assert.Null(operation.BlockedAt);
        Assert.Equal(1L, await CountInventoryReceiptsAsync(operationId));
        Assert.Equal(1m, await SumInventoryRestockAsync(operationId));
    }

    [LocalDbMigrationFact]
    public async Task Worker_does_not_double_restock_when_client_also_retries()
    {
        using var factory = CreateFreshLocalDbFactory();
        using var host = factory.CreateClient();
        var productId = Guid.NewGuid();
        await SeedLocationAndProductAsync(Guid.NewGuid(), productId);
        var order = await CreateProcessingOrderAsync(factory, productId, 3m);
        var cancellation = await CancelAsync(factory, order.OrderId, Guid.NewGuid(), order.LineId, 1m);
        var operationId = Assert.IsType<Guid>(cancellation.OperationId);
        var bothEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var barrier = new RestockCallBarrier(bothEntered, release);
        using var coordinatedFactory = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => ReplaceRestockServiceWithBarrier(services, barrier)));
        using var coordinatedHost = coordinatedFactory.CreateClient();

        var worker = DispatchWorkerOnceAsync(coordinatedFactory.Services, enabled: true, minimumAge: TimeSpan.Zero);
        var clientReplay = DeliverAsync(coordinatedFactory.Services, operationId);
        await bothEntered.Task.WaitAsync(TimeSpan.FromSeconds(30));
        release.TrySetResult();
        await Task.WhenAll(worker, clientReplay);

        var operation = Assert.Single(await ReadWorkerOperationsAsync(coordinatedFactory.Services, order.OrderId));
        Assert.NotNull(operation.InventoryRestockConfirmedAt);
        Assert.Equal(1L, await CountInventoryReceiptsAsync(operationId));
        Assert.Equal(1m, await SumInventoryRestockAsync(operationId));
    }

    [LocalDbMigrationFact]
    public async Task Worker_skips_blocked_operations_and_persists_blocked_state()
    {
        using var factory = CreateFreshLocalDbFactory();
        using var host = factory.CreateClient();
        var productId = Guid.NewGuid();
        await SeedLocationAndProductAsync(Guid.NewGuid(), productId);
        var order = await CreateProcessingOrderAsync(factory, productId, 3m);
        var cancellation = await CancelAsync(factory, order.OrderId, Guid.NewGuid(), order.LineId, 1m);
        var operationId = Assert.IsType<Guid>(cancellation.OperationId);
        Assert.Equal(CancellationRestockStatus.Registered,
            (await RegisterRestockAsync(factory, operationId,
                [new RestockLine(productId, 2m)], "order-partial-cancel")).Status);

        await DispatchWorkerOnceAsync(factory, enabled: true, minimumAge: TimeSpan.Zero);
        var blocked = Assert.Single(await ReadWorkerOperationsAsync(factory, order.OrderId));
        Assert.NotNull(blocked.BlockedAt);
        Assert.Null(blocked.NextAttemptAt);
        Assert.Equal(1, blocked.AttemptCount);
        Assert.Null(blocked.InventoryRestockConfirmedAt);

        await DispatchWorkerOnceAsync(factory, enabled: true, minimumAge: TimeSpan.Zero);
        var stillBlocked = Assert.Single(await ReadWorkerOperationsAsync(factory, order.OrderId));
        Assert.Equal(blocked.BlockedAt, stillBlocked.BlockedAt);
        Assert.Equal(1, stillBlocked.AttemptCount);
        Assert.Equal(1L, await CountInventoryReceiptsAsync(operationId));
        Assert.Equal(2m, await SumInventoryRestockAsync(operationId));
    }

    [LocalDbMigrationFact]
    public async Task Worker_respects_disabled_option()
    {
        using var factory = CreateFreshLocalDbFactory();
        using var host = factory.CreateClient();
        var productId = Guid.NewGuid();
        await SeedLocationAndProductAsync(Guid.NewGuid(), productId);
        var order = await CreateProcessingOrderAsync(factory, productId, 3m);
        var cancellation = await CancelAsync(factory, order.OrderId, Guid.NewGuid(), order.LineId, 1m);
        var operationId = Assert.IsType<Guid>(cancellation.OperationId);

        await DispatchWorkerOnceAsync(factory, enabled: false, minimumAge: TimeSpan.Zero);

        var operation = Assert.Single(await ReadWorkerOperationsAsync(factory, order.OrderId));
        Assert.Null(operation.InventoryRestockConfirmedAt);
        Assert.Equal(0, operation.AttemptCount);
        Assert.Null(operation.BlockedAt);
        Assert.Equal(0L, await CountInventoryReceiptsAsync(operationId));
        Assert.Equal(0m, await SumInventoryRestockAsync(operationId));
    }

    [LocalDbMigrationFact]
    public async Task Worker_persists_bounded_exponential_backoff_for_retryable_delivery()
    {
        using var factory = CreateFreshLocalDbFactory();
        using var host = factory.CreateClient();
        var productId = Guid.NewGuid();
        var order = await CreateProcessingOrderAsync(factory, productId, 3m);
        var cancellation = await CancelAsync(factory, order.OrderId, Guid.NewGuid(), order.LineId, 1m);
        var operationId = Assert.IsType<Guid>(cancellation.OperationId);
        var clock = new FixedClock(DateTimeOffset.UtcNow);
        var options = CreateWorkerOptions(enabled: true, minimumAge: TimeSpan.Zero);

        await DispatchWorkerOnceAsync(factory.Services, options, clock);

        var operation = Assert.Single(await ReadWorkerOperationsAsync(factory, order.OrderId));
        Assert.Equal(1, operation.AttemptCount);
        Assert.Equal(clock.UtcNow.AddSeconds(20), operation.NextAttemptAt);
        Assert.Null(operation.InventoryRestockConfirmedAt);
        Assert.Null(operation.BlockedAt);
        Assert.Equal(0L, await CountInventoryReceiptsAsync(operationId));

        clock.UtcNow = operation.NextAttemptAt!.Value;
        await DispatchWorkerOnceAsync(factory.Services, options, clock);
        var secondAttempt = Assert.Single(await ReadWorkerOperationsAsync(factory, order.OrderId));
        Assert.Equal(2, secondAttempt.AttemptCount);
        Assert.Equal(clock.UtcNow.AddSeconds(40), secondAttempt.NextAttemptAt);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
            await db.Set<OrderCancellationOperation>()
                .Where(item => item.OperationId == operationId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(item => item.AttemptCount, 20)
                    .SetProperty(item => item.NextAttemptAt, (DateTimeOffset?)null));
        }
        clock.UtcNow = secondAttempt.NextAttemptAt!.Value;
        await DispatchWorkerOnceAsync(factory.Services, options, clock);
        var cappedAttempt = Assert.Single(await ReadWorkerOperationsAsync(factory, order.OrderId));
        Assert.Equal(21, cappedAttempt.AttemptCount);
        Assert.Equal(clock.UtcNow.AddMinutes(30), cappedAttempt.NextAttemptAt);
    }

    [Fact]
    public void Settings_bind_from_configuration()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Orders:CancellationRestockWorker:Enabled"] = "true"
            }).Build();
        var services = new ServiceCollection();
        services.AddOrdersFeatures(configuration);

        using var provider = services.BuildServiceProvider();
        var settings = provider.GetRequiredService<IOptions<OrdersOptions>>().Value.CancellationRestockWorker;
        Assert.True(settings.Enabled);
    }

    [Fact]
    public void Production_appsettings_enables_worker()
    {
        var appsettingsPath = FindRepositoryFile(Path.Combine("Presentations", "Api", "appsettings.json"));
        using var document = JsonDocument.Parse(File.ReadAllText(appsettingsPath));
        var enabled = document.RootElement.GetProperty("Orders")
            .GetProperty("CancellationRestockWorker").GetProperty("Enabled").GetBoolean();
        Assert.True(enabled);
    }

    [LocalDbMigrationFact]
    public async Task Worker_is_disabled_by_default()
    {
        using var factory = CreateFreshLocalDbFactory();
        using var host = factory.CreateClient();
        var productId = Guid.NewGuid();
        await SeedLocationAndProductAsync(Guid.NewGuid(), productId);
        var order = await CreateProcessingOrderAsync(factory, productId, 3m);
        var cancellation = await CancelAsync(factory, order.OrderId, Guid.NewGuid(), order.LineId, 1m);
        var operationId = Assert.IsType<Guid>(cancellation.OperationId);

        Assert.False(new OrdersOptions().CancellationRestockWorker.Enabled);
        await DispatchWorkerOnceAsync(factory.Services, new OrdersOptions());

        var operation = Assert.Single(await ReadWorkerOperationsAsync(factory, order.OrderId));
        Assert.Null(operation.InventoryRestockConfirmedAt);
        Assert.Equal(0, operation.AttemptCount);
        Assert.Equal(0L, await CountInventoryReceiptsAsync(operationId));
    }

    private TestApiFactory CreateFreshLocalDbFactory()
    {
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_SQL")));
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_DB")));
        _database = $"OnlineShopTests_{Guid.NewGuid():N}";
        var factory = new TestApiFactory(_database);
        _connectionString = factory.InstanceConnectionString;
        return factory;
    }

    private static string FindRepositoryFile(string relativePath)
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, relativePath);
            if (File.Exists(candidate)) return candidate;
        }
        return Path.Combine(AppContext.BaseDirectory, relativePath);
    }

    private async Task AssertFreshLocalDatabaseAsync()
    {
        Assert.Matches("^OnlineShopTests_[0-9a-f]{32}$", _database);
        var masterConnection = new SqlConnectionStringBuilder(_connectionString) { InitialCatalog = "master" };
        Assert.Contains("(localdb)\\MSSQLLocalDB", masterConnection.DataSource, StringComparison.OrdinalIgnoreCase);
        await using var connection = new SqlConnection(masterConnection.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("SELECT DB_ID(@database)", connection);
        command.Parameters.AddWithValue("@database", _database);
        var databaseId = await command.ExecuteScalarAsync();
        Assert.True(databaseId is null or DBNull,
            $"Refusing to migrate non-fresh LocalDB database '{_database}'.");
    }

    private async Task<SeededOrder> CreateProcessingOrderAsync(TestApiFactory factory, Guid productId,
        decimal quantity)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var order = Order.Create("Cancellation delivery test order");
        order.AddLine(CatalogProductId.From(productId), $"Product {productId:N}", 300m, quantity);
        order.BeginPayment(DateTimeOffset.UtcNow.AddMinutes(20));
        order.MarkPaid("test-payment");
        order.ChangeStatus(OrderStatus.Processing, "test-operator");
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return new SeededOrder(order.Id.Value, order.Lines.Single().Id.Value);
    }

    private static async Task<CancelOrderLinesCommandResult> CancelAsync(TestApiFactory factory, Guid orderId,
        Guid requestKey, Guid lineId, decimal quantity)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var options = scope.ServiceProvider.GetRequiredService<DbContextOptions<OrdersDbContext>>();
        var handler = new CancelOrderLinesCommandHandler(options);
        return await handler.HandleAsync(new CancelOrderLinesCommand(orderId, requestKey,
            [new CancelOrderLineCommand(lineId, quantity)], "test partial cancellation", "test-operator",
            Guid.Parse("33333333-3333-4333-8333-333333333333")));
    }

    private static async Task<OrderCancellationRestockDeliveryResult> DeliverAsync(IServiceProvider services,
        Guid operationId, ICancellationRestockService? overrideService = null)
    {
        await using var scope = services.CreateAsyncScope();
        var options = scope.ServiceProvider.GetRequiredService<DbContextOptions<OrdersDbContext>>();
        var restockService = overrideService ?? scope.ServiceProvider.GetRequiredService<ICancellationRestockService>();
        return await new DeliverOrderCancellationRestockHandler(options, restockService).HandleAsync(operationId);
    }

    private static Task<OrderCancellationRestockDeliveryResult> DeliverAsync(TestApiFactory factory,
        Guid operationId, ICancellationRestockService? overrideService = null) =>
        DeliverAsync(factory.Services, operationId, overrideService);

    private static async Task<CancellationRestockResult> RegisterRestockAsync(TestApiFactory factory,
        Guid operationId, IReadOnlyCollection<RestockLine> lines, string reason)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var restockService = scope.ServiceProvider.GetRequiredService<ICancellationRestockService>();
        return await restockService.RegisterAsync(operationId, lines, reason);
    }

    private static async Task DispatchWorkerOnceAsync(IServiceProvider services, bool enabled, TimeSpan minimumAge)
    {
        await DispatchWorkerOnceAsync(services, CreateWorkerOptions(enabled, minimumAge));
    }

    private static async Task DispatchWorkerOnceAsync(IServiceProvider services, OrdersOptions options,
        IClock? clock = null)
    {
        var workerType = typeof(OrdersDbContext).Assembly.GetType(
            "OnlineShop.Services.Orders.Features.Orders.OrderCancellationRestockWorker");
        Assert.NotNull(workerType);
        var worker = clock is null
            ? ActivatorUtilities.CreateInstance(services, workerType!, Options.Create(options))
            : ActivatorUtilities.CreateInstance(services, workerType!, Options.Create(options), clock);
        var dispatch = workerType!.GetMethod("DispatchPendingOnceAsync",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        Assert.NotNull(dispatch);
        var task = Assert.IsAssignableFrom<Task>(dispatch!.Invoke(worker, [CancellationToken.None]));
        await task.WaitAsync(TimeSpan.FromSeconds(30));
    }

    private static Task DispatchWorkerOnceAsync(TestApiFactory factory, bool enabled, TimeSpan minimumAge) =>
        DispatchWorkerOnceAsync(factory.Services, enabled, minimumAge);

    private static OrdersOptions CreateWorkerOptions(bool enabled, TimeSpan minimumAge)
    {
        var options = new OrdersOptions();
        var property = typeof(OrdersOptions).GetProperty("CancellationRestockWorker");
        Assert.NotNull(property);
        var settings = Activator.CreateInstance(property!.PropertyType);
        Assert.NotNull(settings);
        SetSetting(settings!, "Enabled", enabled);
        SetSetting(settings!, "Interval", TimeSpan.FromMinutes(1));
        SetSetting(settings!, "MinAge", minimumAge);
        SetSetting(settings!, "BatchSize", 50);
        SetSetting(settings!, "BaseBackoff", TimeSpan.FromSeconds(10));
        SetSetting(settings!, "MaxBackoff", TimeSpan.FromMinutes(30));
        property.SetValue(options, settings);
        return options;
    }

    private static void SetSetting(object settings, string name, object value)
    {
        var property = settings.GetType().GetProperty(name);
        Assert.NotNull(property);
        property!.SetValue(settings, value);
    }

    private static async Task<IReadOnlyList<WorkerOperationSnapshot>> ReadWorkerOperationsAsync(
        IServiceProvider services, Guid orderId)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        return await db.Set<OrderCancellationOperation>().AsNoTracking()
            .Where(operation => operation.OrderId == OrderId.From(orderId))
            .Select(operation => new WorkerOperationSnapshot(operation.OperationId,
                operation.InventoryRestockConfirmedAt,
                EF.Property<DateTimeOffset>(operation, "CreatedAt"),
                EF.Property<DateTimeOffset?>(operation, "NextAttemptAt"),
                EF.Property<int>(operation, "AttemptCount"),
                EF.Property<DateTimeOffset?>(operation, "BlockedAt")))
            .ToListAsync();
    }

    private static Task<IReadOnlyList<WorkerOperationSnapshot>> ReadWorkerOperationsAsync(
        TestApiFactory factory, Guid orderId) => ReadWorkerOperationsAsync(factory.Services, orderId);

    private sealed class RestockCallBarrier(TaskCompletionSource bothEntered, TaskCompletionSource release)
    {
        private int _calls;

        internal async Task WaitAsync(CancellationToken cancellationToken)
        {
            if (Interlocked.Increment(ref _calls) == 2)
                bothEntered.TrySetResult();
            await release.Task.WaitAsync(cancellationToken);
        }
    }

    private sealed class BarrierRestockService(ICancellationRestockService inner, RestockCallBarrier barrier)
        : ICancellationRestockService
    {
        public async Task<CancellationRestockResult> RegisterAsync(Guid operationId,
            IReadOnlyCollection<RestockLine> lines, string reason, CancellationToken cancellationToken = default)
        {
            await barrier.WaitAsync(cancellationToken);
            return await inner.RegisterAsync(operationId, lines, reason, cancellationToken);
        }
    }

    private static void ReplaceRestockServiceWithBarrier(IServiceCollection services, RestockCallBarrier barrier)
    {
        var registered = services.Last(descriptor => descriptor.ServiceType == typeof(ICancellationRestockService));
        services.RemoveAll<ICancellationRestockService>();
        services.AddScoped<ICancellationRestockService>(provider =>
        {
            var inner = (ICancellationRestockService)(registered.ImplementationFactory?.Invoke(provider)
                ?? (registered.ImplementationType is { } type
                    ? ActivatorUtilities.CreateInstance(provider, type)
                    : registered.ImplementationInstance!));
            return new BarrierRestockService(inner, barrier);
        });
    }

    private static async Task<OrderDeliverySnapshot> ReadOrderAsync(TestApiFactory factory, Guid orderId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var typedOrderId = OrderId.From(orderId);
        var order = await db.Orders.AsNoTracking().Include(item => item.Lines).Include(item => item.Timeline)
            .SingleAsync(item => item.Id == typedOrderId);
        var operations = await db.Set<OrderCancellationOperation>().AsNoTracking()
            .Include(item => item.RestockLines)
            .Where(item => item.OrderId == typedOrderId)
            .ToListAsync();
        return new OrderDeliverySnapshot(order.Lines.Sum(line => line.CanceledQuantity),
            order.Timeline.Count(entry => entry.Kind == OrderTimelineKind.LineCanceled),
            operations.Select(item => new DeliveryOperationSnapshot(item.OperationId,
                item.InventoryRestockConfirmedAt, item.RestockLines.Select(line => line.Quantity).ToArray())).ToArray());
    }

    private Task SeedLocationAndProductAsync(Guid locationId, Guid productId) => ExecuteSqlAsync(
        "INSERT INTO [Inventory].[StockLocations] ([Id], [Name], [Kind], [Address], [IsActive]) VALUES (@location, N'Cancellation delivery test location', 3, NULL, 1); " +
        "INSERT INTO [Inventory].[StockLedgerEntries] ([Id], [ProductId], [LocationId], [Quantity], [IsInbound], [Kind], [OccurredAt], [Reference]) VALUES (@entry, @product, @location, 10, 1, 5, SYSDATETIMEOFFSET(), N'Cancellation delivery test seed')",
        ("@location", locationId), ("@entry", Guid.NewGuid()), ("@product", productId));

    private Task<long> CountInventoryReceiptsAsync(Guid operationId) => ScalarAsync<long>(
        "SELECT COUNT(*) FROM [Inventory].[CancellationRestockReceipts] WHERE [OperationId] = @operation",
        ("@operation", operationId));

    private Task<decimal> SumInventoryRestockAsync(Guid operationId) => ScalarAsync<decimal>(
        "SELECT COALESCE(SUM([Quantity]), 0) FROM [Inventory].[StockLedgerEntries] WHERE [Reference] = @reference AND [Kind] = 6",
        ("@reference", $"Cancellation {operationId:N}"));

    private Task<decimal> SumInventoryRestockForProductAsync(Guid productId) => ScalarAsync<decimal>(
        "SELECT COALESCE(SUM([Quantity]), 0) FROM [Inventory].[StockLedgerEntries] WHERE [ProductId] = @product AND [Kind] = 6 AND [Reference] LIKE N'Cancellation %'",
        ("@product", productId));

    private async Task ExecuteSqlAsync(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<T> ScalarAsync<T>(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        var scalarResult = await command.ExecuteScalarAsync();
        return (T)Convert.ChangeType(scalarResult!, typeof(T));
    }

    private sealed class DropResponseAfterCommitRestockService(ICancellationRestockService inner)
        : ICancellationRestockService
    {
        private readonly TaskCompletionSource _inventoryCommitted =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _releaseFailure =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        internal RestockCall? LastCall { get; private set; }
        internal Task InventoryCommitted => _inventoryCommitted.Task;
        internal void ReleaseFailure() => _releaseFailure.TrySetResult();

        public async Task<CancellationRestockResult> RegisterAsync(Guid operationId,
            IReadOnlyCollection<RestockLine> lines, string reason, CancellationToken cancellationToken = default)
        {
            LastCall = new RestockCall(operationId, lines.ToArray(), reason);
            await inner.RegisterAsync(operationId, lines, reason, cancellationToken);
            _inventoryCommitted.TrySetResult();
            await _releaseFailure.Task.WaitAsync(cancellationToken);
            throw new IOException("Simulated lost Inventory response after commit.");
        }
    }

    private sealed class CountingRestockService(ICancellationRestockService inner) : ICancellationRestockService
    {
        private int _calls;
        internal int Calls => Volatile.Read(ref _calls);

        public Task<CancellationRestockResult> RegisterAsync(Guid operationId,
            IReadOnlyCollection<RestockLine> lines, string reason, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _calls);
            return inner.RegisterAsync(operationId, lines, reason, cancellationToken);
        }
    }

    private sealed class RecordingRestockService(ICancellationRestockService inner) : ICancellationRestockService
    {
        internal RestockCall? LastCall { get; private set; }

        public Task<CancellationRestockResult> RegisterAsync(Guid operationId,
            IReadOnlyCollection<RestockLine> lines, string reason, CancellationToken cancellationToken = default)
        {
            LastCall = new RestockCall(operationId, lines.ToArray(), reason);
            return inner.RegisterAsync(operationId, lines, reason, cancellationToken);
        }
    }

    private sealed class MismatchedRestockResponseService : ICancellationRestockService
    {
        public Task<CancellationRestockResult> RegisterAsync(Guid operationId,
            IReadOnlyCollection<RestockLine> lines, string reason, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CancellationRestockResult(CancellationRestockStatus.Registered,
                [new CancellationRestockLine(Guid.NewGuid(), lines.Single().Quantity)]));
    }

    private sealed record SeededOrder(Guid OrderId, Guid LineId);
    private sealed record RestockCall(Guid OperationId, IReadOnlyCollection<RestockLine> Lines, string Reason);
    private sealed record DeliveryOperationSnapshot(Guid OperationId, DateTimeOffset? InventoryRestockConfirmedAt,
        IReadOnlyList<decimal> RestockLines);
    private sealed record WorkerOperationSnapshot(Guid OperationId, DateTimeOffset? InventoryRestockConfirmedAt,
        DateTimeOffset CreatedAt, DateTimeOffset? NextAttemptAt, int AttemptCount, DateTimeOffset? BlockedAt);
    private sealed record OrderDeliverySnapshot(decimal CanceledQuantity, int LineCancellationEvents,
        IReadOnlyList<DeliveryOperationSnapshot> Operations);

    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = utcNow;
    }
}
