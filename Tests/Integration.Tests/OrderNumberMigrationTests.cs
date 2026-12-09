using System.Data.Common;
using System.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Integration.Tests.Infrastructure;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Persistence;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Shared.Seedwork.Database;
using Xunit;

namespace OnlineShop.Integration.Tests;

public sealed class OrderNumberMigrationTests
{
    private const string PreviousMigration = "20261209012928_AddCancellationRestockWorkerState";

    [LocalDbMigrationFact]
    public async Task Migration_assigns_unique_stable_numbers_to_legacy_orders_and_new_orders()
    {
        var database = await CreateFreshDatabaseAsync();
        try
        {
            using var efServices = CreateEfServices();
            var options = CreateOptions(database.ConnectionString, efServices);
            await using var db = new OrdersDbContext(options);
            var migrator = db.Database.GetService<IMigrator>();
            await migrator.MigrateAsync(PreviousMigration);
            var legacyIds = new[] { Guid.NewGuid(), Guid.NewGuid() };
            await using (var connection = new SqlConnection(database.ConnectionString))
            {
                await connection.OpenAsync();
                foreach (var id in legacyIds)
                {
                    await using var insert = new SqlCommand("""
                        INSERT INTO [Orders].[Orders] ([Id], [CustomerName], [CreatedAt], [Status], [StatusChangedAt],
                            [ShippingFee], [OrderDiscount], [Currency])
                        VALUES (@id, N'Legacy migration test', SYSUTCDATETIME(), 0, SYSUTCDATETIME(), 0, 0, N'IRR');
                        """, connection);
                    insert.Parameters.AddWithValue("@id", id);
                    await insert.ExecuteNonQueryAsync();
                }
            }

            await migrator.MigrateAsync();
            var persistedOrders = await db.Orders.AsNoTracking()
                .Select(order => new { Id = order.Id.Value, order.OrderNumber }).ToArrayAsync();
            var legacyNumbers = persistedOrders.Where(order => legacyIds.Contains(order.Id))
                .Select(order => order.OrderNumber).Order().ToArray();
            Assert.Equal(2, legacyNumbers.Length);
            Assert.All(legacyNumbers, number => Assert.True(number >= 100001));
            Assert.NotEqual(legacyNumbers[0], legacyNumbers[1]);

            var created = Order.Create("New order number migration test");
            db.Orders.Add(created);
            await db.SaveChangesAsync();
            Assert.True(created.OrderNumber > legacyNumbers.Max());
            var assigned = created.OrderNumber;
            created.AddNote("test", "note");
            await db.SaveChangesAsync();
            Assert.Equal(assigned, await db.Orders.AsNoTracking().Where(order => order.Id == created.Id)
                .Select(order => order.OrderNumber).SingleAsync());

            var concurrentNumbers = await Task.WhenAll(Enumerable.Range(0, 8).Select(async index =>
            {
                await using var concurrentDb = new OrdersDbContext(options);
                var concurrentOrder = Order.Create($"Concurrent order number {index}");
                concurrentDb.Orders.Add(concurrentOrder);
                await concurrentDb.SaveChangesAsync();
                return concurrentOrder.OrderNumber;
            }));
            Assert.Equal(concurrentNumbers.Length, concurrentNumbers.Distinct().Count());
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    [LocalDbMigrationFact]
    public async Task Migration_on_an_empty_database_generates_a_number_on_first_insert()
    {
        var database = await CreateFreshDatabaseAsync();
        try
        {
            using var efServices = CreateEfServices();
            await using var db = new OrdersDbContext(CreateOptions(database.ConnectionString, efServices));
            await db.Database.GetService<IMigrator>().MigrateAsync();
            var order = Order.Create("First order number migration test");
            db.Orders.Add(order);
            await db.SaveChangesAsync();
            Assert.True(order.OrderNumber >= 100001);
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    [LocalDbMigrationFact]
    public async Task Legacy_insert_started_during_order_number_backfill_is_preserved_after_migration()
    {
        var database = await CreateFreshDatabaseAsync();
        var migrationApplicationName = $"OrderNumberMigration-{Guid.NewGuid():N}";
        var coordinatorApplicationName = $"OrderNumberCoordinator-{Guid.NewGuid():N}";
        var writerApplicationName = $"OrderNumberLegacyWriter-{Guid.NewGuid():N}";
        SqlConnection? coordinator = null;
        OrdersDbContext? migrationDb = null;
        Task? migrationTask = null;
        Task? writerTask = null;
        var resumeMigration = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            using var efServices = CreateEfServices();
            var setupOptions = CreateOptions(database.ConnectionString, efServices);
            await using (var setupDb = new OrdersDbContext(setupOptions))
                await setupDb.Database.GetService<IMigrator>().MigrateAsync(PreviousMigration);

            var expectedIds = Enumerable.Range(0, 3).Select(_ => Guid.NewGuid()).ToArray();
            await InsertLegacyOrdersAsync(database.ConnectionString, expectedIds);

            var coordinatorConnectionString = new SqlConnectionStringBuilder(database.ConnectionString)
            {
                ApplicationName = coordinatorApplicationName
            }.ConnectionString;
            coordinator = new SqlConnection(coordinatorConnectionString);
            await coordinator.OpenAsync();

            var migrationConnectionString = new SqlConnectionStringBuilder(database.ConnectionString)
            {
                ApplicationName = migrationApplicationName,
                ConnectTimeout = 5
            }.ConnectionString;
            var backfillReached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var migrationOptions = new DbContextOptionsBuilder<OrdersDbContext>()
                .UseSqlServer(migrationConnectionString)
                .UseInternalServiceProvider(efServices)
                .AddInterceptors(new OrderNumberBackfillGateInterceptor(backfillReached, resumeMigration.Task))
                .Options;
            migrationDb = new OrdersDbContext(migrationOptions);
            var migrationConnection = (SqlConnection)migrationDb.Database.GetDbConnection();
            await migrationConnection.OpenAsync();
            var migrationSessionId = await GetSessionIdAsync(migrationConnection);
            migrationTask = migrationDb.Database.GetService<IMigrator>().MigrateAsync();
            await backfillReached.Task.WaitAsync(TimeSpan.FromSeconds(20));

            var concurrentWriterId = Guid.NewGuid();
            writerTask = InsertLegacyOrderAsync(database.ConnectionString, writerApplicationName, concurrentWriterId);
            await WaitForBlockedRequestAsync(coordinator, writerApplicationName,
                migrationSessionId, writerTask, TimeSpan.FromSeconds(20));

            resumeMigration.TrySetResult();
            await migrationTask.WaitAsync(TimeSpan.FromSeconds(30));
            await writerTask.WaitAsync(TimeSpan.FromSeconds(30));

            var allIds = expectedIds.Append(concurrentWriterId).ToArray();
            var firstRead = await ReadOrderNumbersAsync(database.ConnectionString, allIds);
            Assert.Equal(allIds.Length, firstRead.Count);
            Assert.Equal(allIds.Length, firstRead.Select(row => row.Id).Distinct().Count());
            Assert.All(firstRead, row => Assert.NotNull(row.OrderNumber));
            Assert.Equal(firstRead.Count, firstRead.Select(row => row.OrderNumber).Distinct().Count());

            var secondRead = await ReadOrderNumbersAsync(database.ConnectionString, allIds);
            Assert.Equal(firstRead.OrderBy(row => row.Id), secondRead.OrderBy(row => row.Id));

            var postMigrationId = Guid.NewGuid();
            await InsertLegacyOrderAsync(database.ConnectionString, $"OrderNumberPostMigration-{Guid.NewGuid():N}", postMigrationId);
            var postMigration = await ReadOrderNumbersAsync(database.ConnectionString, [postMigrationId]);
            Assert.Single(postMigration);
            Assert.NotNull(postMigration[0].OrderNumber);
            Assert.DoesNotContain(firstRead, row => row.OrderNumber == postMigration[0].OrderNumber);
        }
        finally
        {
            resumeMigration.TrySetResult();

            if (migrationTask is not null)
                await IgnoreFailureDuringCleanupAsync(migrationTask);
            if (writerTask is not null)
                await IgnoreFailureDuringCleanupAsync(writerTask);
            if (migrationDb is not null)
                await migrationDb.DisposeAsync();
            if (coordinator is not null)
                await coordinator.DisposeAsync();
            await DropDatabaseAsync(database);
        }
    }

    private static async Task InsertLegacyOrdersAsync(string connectionString, IEnumerable<Guid> ids)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        foreach (var id in ids)
            await InsertLegacyOrderAsync(connection, id);
    }

    private static async Task InsertLegacyOrderAsync(string connectionString, string applicationName, Guid id)
    {
        var taggedConnectionString = new SqlConnectionStringBuilder(connectionString)
        {
            ApplicationName = applicationName,
            ConnectTimeout = 5
        }.ConnectionString;
        await using var connection = new SqlConnection(taggedConnectionString);
        await connection.OpenAsync();
        await InsertLegacyOrderAsync(connection, id);
    }

    private static async Task InsertLegacyOrderAsync(string connectionString, Guid id)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await InsertLegacyOrderAsync(connection, id);
    }

    private static async Task InsertLegacyOrderAsync(SqlConnection connection, Guid id)
    {
        await using var command = new SqlCommand("""
            INSERT INTO [Orders].[Orders] ([Id], [CustomerName], [CreatedAt], [Status], [StatusChangedAt],
                [ShippingFee], [OrderDiscount], [Currency])
            VALUES (@id, N'Concurrent legacy migration test', SYSUTCDATETIME(), 0, SYSUTCDATETIME(), 0, 0, N'IRR');
            """, connection) { CommandTimeout = 25 };
        command.Parameters.AddWithValue("@id", id);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<int> GetSessionIdAsync(SqlConnection connection)
    {
        await using var command = new SqlCommand("SELECT @@SPID;", connection);
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    private static async Task WaitForBlockedRequestAsync(SqlConnection observer,
        string applicationName, int expectedBlockingSessionId, Task writerTask, TimeSpan timeout)
    {
        var stopwatch = Stopwatch.StartNew();
        while (stopwatch.Elapsed < timeout)
        {
            if (writerTask.IsFaulted || writerTask.IsCanceled)
                await writerTask;
            if (writerTask.IsCompletedSuccessfully)
                throw new InvalidOperationException("The legacy writer completed before SQL Server exposed its lock wait; overlap was not proven.");

            await using var command = new SqlCommand("""
                SELECT TOP (1) r.session_id, r.blocking_session_id, r.wait_type, r.wait_resource
                FROM sys.dm_exec_requests AS r
                INNER JOIN sys.dm_exec_sessions AS s ON s.session_id = r.session_id
                WHERE s.program_name = @applicationName
                    AND r.wait_type LIKE 'LCK_M_%'
                    AND r.blocking_session_id = @expectedBlockingSessionId
                ORDER BY r.session_id;
                """, observer) { CommandTimeout = 5 };
            command.Parameters.AddWithValue("@applicationName", applicationName);
            command.Parameters.AddWithValue("@expectedBlockingSessionId", expectedBlockingSessionId);
            await using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
                return;
            await Task.Delay(TimeSpan.FromMilliseconds(50));
        }

        throw new TimeoutException($"SQL Server did not expose the expected blocked request for '{applicationName}' within {timeout}.");
    }

    private static async Task<IReadOnlyList<PersistedOrderNumber>> ReadOrderNumbersAsync(string connectionString,
        IReadOnlyCollection<Guid> ids)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        var parameters = ids.Select((id, index) => (id, name: $"@id{index}")).ToArray();
        var inClause = string.Join(", ", parameters.Select(parameter => parameter.name));
        await using var command = new SqlCommand($"""
            SELECT [Id], [OrderNumber]
            FROM [Orders].[Orders]
            WHERE [Id] IN ({inClause})
            ORDER BY [Id];
            """, connection) { CommandTimeout = 10 };
        foreach (var parameter in parameters)
            command.Parameters.AddWithValue(parameter.name, parameter.id);
        var result = new List<PersistedOrderNumber>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            result.Add(new PersistedOrderNumber(reader.GetGuid(0), reader.IsDBNull(1) ? null : reader.GetInt64(1)));
        return result;
    }

    private static async Task IgnoreFailureDuringCleanupAsync(Task task)
    {
        try
        {
            await task.WaitAsync(TimeSpan.FromSeconds(30));
        }
        catch
        {
            // Preserve the original test failure while allowing database cleanup.
        }
    }

    private sealed record PersistedOrderNumber(Guid Id, long? OrderNumber);

    private sealed class OrderNumberBackfillGateInterceptor(
        TaskCompletionSource backfillReached, Task resumeMigration) : DbCommandInterceptor
    {
        private const string BackfillSql = "UPDATE [Orders].[Orders] SET [OrderNumber] = NEXT VALUE FOR [Orders].[OrderNumberSequence]";

        public override async ValueTask<int> NonQueryExecutedAsync(DbCommand command,
            CommandExecutedEventData eventData, int result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains(BackfillSql, StringComparison.OrdinalIgnoreCase))
            {
                backfillReached.TrySetResult();
                await resumeMigration.WaitAsync(TimeSpan.FromSeconds(20), cancellationToken);
            }

            return result;
        }
    }

    private static ServiceProvider CreateEfServices() => new ServiceCollection()
        .AddEntityFrameworkSqlServer()
        .AddSingleton<IDomainEventDispatcher, NoOpDomainEventDispatcher>()
        .BuildServiceProvider();

    private static DbContextOptions<OrdersDbContext> CreateOptions(string connectionString,
        ServiceProvider efServices) => new DbContextOptionsBuilder<OrdersDbContext>().UseSqlServer(connectionString)
        .UseInternalServiceProvider(efServices).Options;

    private static async Task<MigrationDatabase> CreateFreshDatabaseAsync()
    {
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_SQL")));
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_DB")));
        var databaseName = $"OnlineShopOrderNumberMigration_{Guid.NewGuid():N}";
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

    private sealed record MigrationDatabase(string Name, string ConnectionString, string MasterConnectionString);
    private sealed class NoOpDomainEventDispatcher : IDomainEventDispatcher
    {
        public Task DispatchAsync(IReadOnlyCollection<IDomainEvent> events, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
