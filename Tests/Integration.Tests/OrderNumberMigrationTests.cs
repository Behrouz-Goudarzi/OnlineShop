using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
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
