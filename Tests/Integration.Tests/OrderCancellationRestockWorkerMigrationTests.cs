using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Integration.Tests.Infrastructure;
using OnlineShop.Services.Orders.Features.Orders;
using OnlineShop.Services.Orders.Features.Orders.Commands.CancelOrderLines;
using OnlineShop.Services.Orders.Persistence;
using OnlineShop.Shared;
using OnlineShop.Shared.Seedwork.Database;
using OnlineShop.Shared.Seedwork;
using Xunit;

namespace OnlineShop.Integration.Tests;

public sealed class OrderCancellationRestockWorkerMigrationTests
{
    private const string PreviousMigration = "20261204192346_AddOrderCancellationInitiatedBy";

    [LocalDbMigrationFact]
    public async Task Migration_backfills_existing_pending_operation_state()
    {
        var database = await CreateFreshDatabaseAsync();
        try
        {
            using var efServices = CreateEfServices();
            var options = CreateOptions(database.ConnectionString, efServices);
            await using var db = new OrdersDbContext(options);
            await db.Database.GetService<IMigrator>().MigrateAsync(PreviousMigration);
            var operationId = await InsertLegacyPendingOperationAsync(database.ConnectionString);

            await db.Database.GetService<IMigrator>().MigrateAsync();

            var state = await db.Set<OrderCancellationOperation>().AsNoTracking()
                .Where(operation => operation.OperationId == operationId)
                .Select(operation => new WorkerState(
                    EF.Property<DateTimeOffset>(operation, "CreatedAt"),
                    EF.Property<DateTimeOffset?>(operation, "NextAttemptAt"),
                    EF.Property<int>(operation, "AttemptCount"),
                    EF.Property<DateTimeOffset?>(operation, "BlockedAt")))
                .SingleAsync();
            Assert.NotEqual(default, state.CreatedAt);
            Assert.Null(state.NextAttemptAt);
            Assert.Equal(0, state.AttemptCount);
            Assert.Null(state.BlockedAt);
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    [LocalDbMigrationFact]
    public async Task Migration_down_removes_worker_columns_and_index()
    {
        var database = await CreateFreshDatabaseAsync();
        try
        {
            using var efServices = CreateEfServices();
            await using var db = new OrdersDbContext(CreateOptions(database.ConnectionString, efServices));
            var migrator = db.Database.GetService<IMigrator>();
            await migrator.MigrateAsync();
            await migrator.MigrateAsync(PreviousMigration);

            var columns = await ScalarAsync<int>(database.ConnectionString, """
                SELECT COUNT(*) FROM sys.columns
                WHERE object_id = OBJECT_ID(N'[Orders].[OrderCancellationOperations]')
                  AND name IN (N'CreatedAt', N'NextAttemptAt', N'AttemptCount', N'BlockedAt');
                """);
            var indexes = await ScalarAsync<int>(database.ConnectionString, """
                SELECT COUNT(*) FROM sys.indexes
                WHERE object_id = OBJECT_ID(N'[Orders].[OrderCancellationOperations]')
                  AND name = N'IX_OrderCancellationOperations_InventoryRestockConfirmedAt_BlockedAt_NextAttemptAt';
                """);
            Assert.Equal(0, columns);
            Assert.Equal(0, indexes);

            await migrator.MigrateAsync();
            var restoredColumns = await ScalarAsync<int>(database.ConnectionString, """
                SELECT COUNT(*) FROM sys.columns
                WHERE object_id = OBJECT_ID(N'[Orders].[OrderCancellationOperations]')
                  AND name IN (N'CreatedAt', N'NextAttemptAt', N'AttemptCount', N'BlockedAt');
                """);
            Assert.Equal(4, restoredColumns);
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    [LocalDbMigrationFact]
    public async Task Legacy_pending_operation_is_eligible_in_worker_query_after_migration()
    {
        var database = await CreateFreshDatabaseAsync();
        try
        {
            using var efServices = CreateEfServices();
            await using var db = new OrdersDbContext(CreateOptions(database.ConnectionString, efServices));
            await db.Database.GetService<IMigrator>().MigrateAsync(PreviousMigration);
            var operationId = await InsertLegacyPendingOperationAsync(database.ConnectionString);
            await db.Database.GetService<IMigrator>().MigrateAsync();

            var clock = new FixedClock(DateTimeOffset.UtcNow.AddMinutes(1));
            var eligible = await OrderCancellationRestockWorker.GetPendingOperationIdsAsync(
                db, clock, TimeSpan.Zero, 50, CancellationToken.None);

            Assert.Contains(operationId, eligible);
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    [LocalDbMigrationFact]
    public async Task Worker_respects_min_age_for_backfilled_rows()
    {
        var database = await CreateFreshDatabaseAsync();
        try
        {
            using var efServices = CreateEfServices();
            await using var db = new OrdersDbContext(CreateOptions(database.ConnectionString, efServices));
            await db.Database.GetService<IMigrator>().MigrateAsync(PreviousMigration);
            var operationId = await InsertLegacyPendingOperationAsync(database.ConnectionString);
            await db.Database.GetService<IMigrator>().MigrateAsync();
            var clock = new FixedClock(DateTimeOffset.UtcNow);

            await db.Set<OrderCancellationOperation>()
                .Where(operation => operation.OperationId == operationId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(operation => operation.CreatedAt, clock.UtcNow));
            var tooYoung = await OrderCancellationRestockWorker.GetPendingOperationIdsAsync(
                db, clock, TimeSpan.FromSeconds(30), 50, CancellationToken.None);

            clock.UtcNow = clock.UtcNow.AddSeconds(31);
            await db.Set<OrderCancellationOperation>()
                .Where(operation => operation.OperationId == operationId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(operation => operation.CreatedAt, clock.UtcNow.AddSeconds(-31)));
            var oldEnough = await OrderCancellationRestockWorker.GetPendingOperationIdsAsync(
                db, clock, TimeSpan.FromSeconds(30), 50, CancellationToken.None);

            Assert.DoesNotContain(operationId, tooYoung);
            Assert.Contains(operationId, oldEnough);
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    private static ServiceProvider CreateEfServices() => new ServiceCollection()
        .AddEntityFrameworkSqlServer()
        .AddSingleton<IDomainEventDispatcher, NoOpDomainEventDispatcher>()
        .BuildServiceProvider();

    private static DbContextOptions<OrdersDbContext> CreateOptions(string connectionString,
        ServiceProvider efServices) =>
        new DbContextOptionsBuilder<OrdersDbContext>().UseSqlServer(connectionString)
            .UseInternalServiceProvider(efServices).Options;

    private static async Task<Guid> InsertLegacyPendingOperationAsync(string connectionString)
    {
        var orderId = Guid.NewGuid();
        var operationId = Guid.NewGuid();
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using (var orderCommand = new SqlCommand("""
            INSERT INTO [Orders].[Orders]
                ([Id], [CustomerName], [CreatedAt], [Status], [StatusChangedAt], [ShippingFee], [OrderDiscount], [Currency])
            VALUES (@order, N'Legacy cancellation migration test order', SYSDATETIMEOFFSET(), 0,
                SYSDATETIMEOFFSET(), 0, 0, N'IRR');
            """, connection))
        {
            orderCommand.Parameters.AddWithValue("@order", orderId);
            await orderCommand.ExecuteNonQueryAsync();
        }

        await using var command = new SqlCommand("""
            INSERT INTO [Orders].[OrderCancellationOperations]
                ([OperationId], [OrderId], [RequestKey], [InitiatedByUserId], [Fingerprint], [OrderStatus],
                 [OrderStatusTitle], [CanceledAmount], [TotalCanceledAmount], [RestockedLines],
                 [InventoryRestockConfirmedAt])
            VALUES (@operation, @order, @request, NULL, N'legacy-fingerprint', 2, N'Processing', 0, 0, 0, NULL);
            """, connection);
        command.Parameters.AddWithValue("@operation", operationId);
        command.Parameters.AddWithValue("@order", orderId);
        command.Parameters.AddWithValue("@request", Guid.NewGuid());
        await command.ExecuteNonQueryAsync();
        return operationId;
    }

    private static async Task<MigrationDatabase> CreateFreshDatabaseAsync()
    {
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_SQL")));
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_DB")));
        var databaseName = $"OnlineShopCancellationWorkerMigration_{Guid.NewGuid():N}";
        var builder = new SqlConnectionStringBuilder(TestApiFactory.ConnectionString);
        Assert.Contains("(localdb)\\MSSQLLocalDB", builder.DataSource, StringComparison.OrdinalIgnoreCase);
        var master = new SqlConnectionStringBuilder(builder.ConnectionString) { InitialCatalog = "master" };
        await using var connection = new SqlConnection(master.ConnectionString);
        await connection.OpenAsync();
        await using (var create = new SqlCommand($"CREATE DATABASE [{databaseName}]", connection))
            await create.ExecuteNonQueryAsync();
        builder.InitialCatalog = databaseName;
        return new MigrationDatabase(databaseName, builder.ConnectionString, master.ConnectionString);
    }

    private static async Task DropDatabaseAsync(MigrationDatabase database)
    {
        await using var connection = new SqlConnection(database.MasterConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand($"ALTER DATABASE [{database.Name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{database.Name}]", connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<T> ScalarAsync<T>(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        return (T)Convert.ChangeType(await command.ExecuteScalarAsync()!, typeof(T))!;
    }

    private sealed record MigrationDatabase(string Name, string ConnectionString, string MasterConnectionString);
    private sealed record WorkerState(DateTimeOffset CreatedAt, DateTimeOffset? NextAttemptAt, int AttemptCount,
        DateTimeOffset? BlockedAt);

    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = utcNow;
    }

    private sealed class NoOpDomainEventDispatcher : IDomainEventDispatcher
    {
        public Task DispatchAsync(IReadOnlyCollection<IDomainEvent> events,
            CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
