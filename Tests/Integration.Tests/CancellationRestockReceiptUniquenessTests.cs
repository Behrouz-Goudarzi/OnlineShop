using Microsoft.Data.SqlClient;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

public sealed class CancellationRestockReceiptUniquenessTests
{
    [LocalDbMigrationFact]
    public async Task U1_duplicate_operation_id_is_rejected_by_database_primary_key()
    {
        var databaseName = $"OnlineShopRestockReceiptUniqueness_{Guid.NewGuid():N}";
        using var factory = new TestApiFactory(databaseName);
        var connectionString = factory.InstanceConnectionString;
        var databaseCreated = false;
        try
        {
            await AssertFreshLocalDatabaseAsync(connectionString, databaseName);
            databaseCreated = true;
            using var host = factory.CreateClient();
            var operationId = Guid.NewGuid();

            await InsertReceiptAsync(connectionString, operationId);
            var duplicate = await Assert.ThrowsAsync<SqlException>(
                () => InsertReceiptAsync(connectionString, operationId));

            Assert.True(duplicate.Number is 2601 or 2627,
                $"Expected a unique-key violation, got SQL error {duplicate.Number}.");
        }
        finally
        {
            if (databaseCreated) await DropDatabaseAsync(connectionString, databaseName);
        }
    }

    [LocalDbMigrationFact]
    public async Task U2_distinct_operation_ids_are_both_accepted()
    {
        var databaseName = $"OnlineShopRestockReceiptUniqueness_{Guid.NewGuid():N}";
        using var factory = new TestApiFactory(databaseName);
        var connectionString = factory.InstanceConnectionString;
        var databaseCreated = false;
        try
        {
            await AssertFreshLocalDatabaseAsync(connectionString, databaseName);
            databaseCreated = true;
            using var host = factory.CreateClient();
            await InsertReceiptAsync(connectionString, Guid.NewGuid());
            await InsertReceiptAsync(connectionString, Guid.NewGuid());

            Assert.Equal(2, await CountReceiptsAsync(connectionString));
        }
        finally
        {
            if (databaseCreated) await DropDatabaseAsync(connectionString, databaseName);
        }
    }

    private static async Task InsertReceiptAsync(string connectionString, Guid operationId)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("""
            INSERT INTO [Inventory].[CancellationRestockReceipts]
                ([OperationId], [Fingerprint], [Reason], [CreatedAt])
            VALUES (@operation, N'test-fingerprint', N'uniqueness-test', @createdAt);
            """, connection);
        command.Parameters.AddWithValue("@operation", operationId);
        command.Parameters.AddWithValue("@createdAt", DateTimeOffset.UtcNow);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<int> CountReceiptsAsync(string connectionString)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(
            "SELECT COUNT(*) FROM [Inventory].[CancellationRestockReceipts]", connection);
        return Convert.ToInt32(await command.ExecuteScalarAsync());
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
        await using var command = new SqlCommand($"""
            IF DB_ID(N'{databaseName}') IS NOT NULL
            BEGIN
                ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                DROP DATABASE [{databaseName}];
            END
            """, connection);
        await command.ExecuteNonQueryAsync();
    }
}
