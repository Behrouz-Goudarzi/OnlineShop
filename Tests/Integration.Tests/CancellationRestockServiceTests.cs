using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Integration.Tests.Infrastructure;
using OnlineShop.Shared.Contracts;
using Xunit;

namespace OnlineShop.Integration.Tests;

public sealed class CancellationRestockServiceTests
{
    private string _connectionString = string.Empty;
    private string _database = string.Empty;

    [LocalDbMigrationFact]
    public async Task Cancellation_restock_is_atomic_and_idempotent_at_the_inventory_boundary()
    {
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_SQL")));
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_DB")));

        var databaseName = $"OnlineShopTests_{Guid.NewGuid():N}";
        using var factory = new TestApiFactory(databaseName);
        _connectionString = factory.InstanceConnectionString;
        _database = factory.InstanceDatabase;
        await AssertFreshLocalDatabaseAsync();
        using var host = factory.CreateClient(); // Starts migrations; the test invokes the service directly.

        var locationId = Guid.NewGuid();
        var firstProduct = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var secondProduct = Guid.Parse("00000000-0000-0000-0000-000000000002");
        var missingLocationProduct = Guid.NewGuid();
        var atomicRollbackProduct = Guid.NewGuid();
        var saveFailureProduct = Guid.NewGuid();
        await SeedLocationAndProductAsync(locationId, firstProduct);
        await SeedProductAsync(locationId, secondProduct);
        await SeedProductAsync(locationId, atomicRollbackProduct);
        await SeedProductAsync(locationId, saveFailureProduct);
        await SeedWaitingSubscriptionAsync(firstProduct);
        await SeedWaitingSubscriptionAsync(secondProduct);
        await SeedWaitingSubscriptionAsync(missingLocationProduct);
        await SeedWaitingSubscriptionAsync(atomicRollbackProduct);
        await SeedWaitingSubscriptionAsync(saveFailureProduct);

        var operationId = Guid.NewGuid();
        var firstCall = RegisterAsync(factory, operationId,
            [new RestockLine(firstProduct, 1m), new RestockLine(secondProduct, 2m)], "partial cancellation");
        var concurrentReplay = RegisterAsync(factory, operationId,
            [new RestockLine(secondProduct, 2.0m), new RestockLine(firstProduct, 1.0m)], "partial cancellation");
        var results = await Task.WhenAll(firstCall, concurrentReplay).WaitAsync(TimeSpan.FromSeconds(30));
        Assert.All(results, result => Assert.Equal(CancellationRestockStatus.Registered, result.Status));
        var expectedLines = new[] { new CancellationRestockLine(firstProduct, 1m),
            new CancellationRestockLine(secondProduct, 2m) }.OrderBy(line => line.ProductId).ToArray();
        Assert.All(results, result => Assert.Equal(expectedLines, result.Lines.OrderBy(line => line.ProductId)));

        var replay = await RegisterAsync(factory, operationId,
            [new RestockLine(firstProduct, 1.00m), new RestockLine(secondProduct, 2.000m)], "partial cancellation");
        Assert.Equal(CancellationRestockStatus.Registered, replay.Status);
        Assert.Equal(1L, await CountReturnRestocksAsync(operationId, firstProduct));
        Assert.Equal(1L, await CountReturnRestocksAsync(operationId, secondProduct));
        Assert.Equal(2L, await CountReceiptLinesAsync(operationId));
        Assert.Equal(1m, await SumRestockQuantityAsync(operationId, firstProduct));
        Assert.Equal(2m, await SumRestockQuantityAsync(operationId, secondProduct));
        Assert.Equal(1m, await SumReceiptQuantityAsync(operationId, firstProduct));
        Assert.Equal(2m, await SumReceiptQuantityAsync(operationId, secondProduct));
        Assert.Equal(1L, await CountNotificationsAsync(firstProduct));
        Assert.Equal(1L, await CountNotificationsAsync(secondProduct));

        var ambiguousOperationId = Guid.NewGuid();
        var legacyOriginalSerialization = $"prefix\n{firstProduct:N}:1\n{secondProduct:N}:2";
        var legacyReplaySerialization = string.Join('\n', "prefix", $"{firstProduct:N}:1", $"{secondProduct:N}:2");
        Assert.Equal(legacyOriginalSerialization, legacyReplaySerialization);
        var ambiguousOriginal = await RegisterAsync(factory, ambiguousOperationId,
            [new RestockLine(secondProduct, 2m)], $"prefix\n{firstProduct:N}:1");
        Assert.Equal(CancellationRestockStatus.Registered, ambiguousOriginal.Status);
        var ambiguousReplay = await RegisterAsync(factory, ambiguousOperationId,
            [new RestockLine(firstProduct, 1m), new RestockLine(secondProduct, 2m)], "prefix");
        Assert.Equal(CancellationRestockStatus.OperationConflict, ambiguousReplay.Status);
        Assert.Empty(ambiguousReplay.Lines);
        Assert.Equal(1L, await CountReceiptsAsync(ambiguousOperationId));
        Assert.Equal(1L, await CountReceiptLinesAsync(ambiguousOperationId));
        Assert.Equal(0L, await CountReturnRestocksAsync(ambiguousOperationId, firstProduct));
        Assert.Equal(1L, await CountReturnRestocksAsync(ambiguousOperationId, secondProduct));

        var nonPositiveLineOperationId = Guid.NewGuid();
        await Assert.ThrowsAsync<ArgumentException>(() => RegisterAsync(factory, nonPositiveLineOperationId,
            [new RestockLine(saveFailureProduct, 2m), new RestockLine(saveFailureProduct, -1m)], "invalid line"));
        Assert.Equal(0L, await CountReceiptsAsync(nonPositiveLineOperationId));
        Assert.Equal(0L, await CountReturnRestocksAsync(nonPositiveLineOperationId, saveFailureProduct));

        var precisionLineOperationId = Guid.NewGuid();
        await Assert.ThrowsAsync<ArgumentException>(() => RegisterAsync(factory, precisionLineOperationId,
            [new RestockLine(saveFailureProduct, 1.00001m), new RestockLine(saveFailureProduct, 0.99999m)], "invalid precision"));
        Assert.Equal(0L, await CountReceiptsAsync(precisionLineOperationId));
        Assert.Equal(0L, await CountReturnRestocksAsync(precisionLineOperationId, saveFailureProduct));

        var oversizedTotalOperationId = Guid.NewGuid();
        await Assert.ThrowsAsync<ArgumentException>(() => RegisterAsync(factory, oversizedTotalOperationId,
            [new RestockLine(saveFailureProduct, 99999999999999.9999m), new RestockLine(saveFailureProduct, 0.0001m)], "oversized total"));
        Assert.Equal(0L, await CountReceiptsAsync(oversizedTotalOperationId));
        Assert.Equal(0L, await CountReturnRestocksAsync(oversizedTotalOperationId, saveFailureProduct));
        Assert.Equal(0L, await CountNotificationsAsync(saveFailureProduct));

        var conflict = await RegisterAsync(factory, operationId,
            [new RestockLine(firstProduct, 3m), new RestockLine(secondProduct, 2m)], "partial cancellation");
        Assert.Equal(CancellationRestockStatus.OperationConflict, conflict.Status);
        Assert.Empty(conflict.Lines);
        Assert.Equal(1L, await CountReturnRestocksAsync(operationId, firstProduct));

        var independentOperationId = Guid.NewGuid();
        var independent = await RegisterAsync(factory, independentOperationId,
            [new RestockLine(firstProduct, 1m), new RestockLine(secondProduct, 2m)], "partial cancellation");
        Assert.Equal(CancellationRestockStatus.Registered, independent.Status);
        Assert.Equal(2L, await CountReturnRestocksAsyncForProduct(firstProduct));
        Assert.Equal(3L, await CountReturnRestocksAsyncForProduct(secondProduct));
        Assert.Equal(1L, await CountNotificationsAsync(firstProduct));
        Assert.Equal(1L, await CountNotificationsAsync(secondProduct));

        var missingOperationId = Guid.NewGuid();
        var rejected = await RegisterAsync(factory, missingOperationId,
            [new RestockLine(atomicRollbackProduct, 4m), new RestockLine(missingLocationProduct, 1m)], "partial cancellation");
        Assert.Equal(CancellationRestockStatus.MissingLocation, rejected.Status);
        Assert.Empty(rejected.Lines);
        Assert.Equal(0L, await CountReceiptsAsync(missingOperationId));
        Assert.Equal(0L, await CountReturnRestocksAsync(missingOperationId, atomicRollbackProduct));
        Assert.Equal(0L, await CountReturnRestocksAsync(missingOperationId, missingLocationProduct));
        Assert.Equal(0L, await CountNotificationsAsync(atomicRollbackProduct));
        Assert.Equal(0L, await CountNotificationsAsync(missingLocationProduct));

        var failedOperationId = Guid.NewGuid();
        await CreateFailingReceiptTriggerAsync();
        try
        {
            var failure = await Assert.ThrowsAsync<DbUpdateException>(() => RegisterAsync(factory, failedOperationId,
                [new RestockLine(saveFailureProduct, 5m)], "partial cancellation"));
            Assert.Contains("Injected pre-commit failure", failure.ToString(), StringComparison.Ordinal);
        }
        finally
        {
            await DropFailingReceiptTriggerAsync();
        }
        Assert.Equal(0L, await CountReceiptsAsync(failedOperationId));
        Assert.Equal(0L, await CountReturnRestocksAsync(failedOperationId, saveFailureProduct));
        Assert.Equal(0L, await CountNotificationsAsync(saveFailureProduct));
        Assert.Equal(1L, await CountNotificationsAsync(firstProduct));
    }

    private static async Task<CancellationRestockResult> RegisterAsync(TestApiFactory factory, Guid operationId,
        IReadOnlyCollection<RestockLine> lines, string reason)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<ICancellationRestockService>();
        return await service.RegisterAsync(operationId, lines, reason);
    }

    private async Task AssertFreshLocalDatabaseAsync()
    {
        Assert.Matches("^OnlineShopTests_[0-9a-f]{32}$", _database);
        var connectionString = new SqlConnectionStringBuilder(_connectionString)
        {
            InitialCatalog = "master"
        };
        Assert.Contains("(localdb)\\MSSQLLocalDB", connectionString.DataSource, StringComparison.OrdinalIgnoreCase);
        await using var connection = new SqlConnection(connectionString.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("SELECT DB_ID(@database)", connection);
        command.Parameters.AddWithValue("@database", _database);
        var existing = await command.ExecuteScalarAsync();
        Assert.True(existing is null or DBNull,
            $"Refusing to migrate non-fresh LocalDB database '{_database}'.");
    }

    private Task SeedLocationAndProductAsync(Guid locationId, Guid productId) => StatementAsync(
        "INSERT INTO [Inventory].[StockLocations] ([Id], [Name], [Kind], [Address], [IsActive]) VALUES (@location, N'Cancellation test location', 3, NULL, 1); " +
        "INSERT INTO [Inventory].[StockLedgerEntries] ([Id], [ProductId], [LocationId], [Quantity], [IsInbound], [Kind], [OccurredAt], [Reference]) VALUES (@entry, @product, @location, 10, 1, 5, SYSDATETIMEOFFSET(), N'Cancellation restock test seed')",
        ("@location", locationId), ("@entry", Guid.NewGuid()), ("@product", productId));

    private Task SeedProductAsync(Guid locationId, Guid productId) => StatementAsync(
        "INSERT INTO [Inventory].[StockLedgerEntries] ([Id], [ProductId], [LocationId], [Quantity], [IsInbound], [Kind], [OccurredAt], [Reference]) VALUES (@entry, @product, @location, 10, 1, 5, SYSDATETIMEOFFSET(), N'Cancellation restock test seed')",
        ("@entry", Guid.NewGuid()), ("@product", productId), ("@location", locationId));

    private Task SeedWaitingSubscriptionAsync(Guid productId) => StatementAsync(
        "INSERT INTO [Inventory].[BackInStockSubscriptions] ([Id], [ProductId], [Email], [CreatedAt], [NotifiedAt]) VALUES (@id, @product, @email, SYSDATETIMEOFFSET(), NULL)",
        ("@id", Guid.NewGuid()), ("@product", productId), ("@email", $"{Guid.NewGuid():N}@example.test"));

    private Task<long> CountReturnRestocksAsync(Guid operationId, Guid productId) => CountAsync(
        "SELECT COUNT(*) FROM [Inventory].[StockLedgerEntries] WHERE [Reference] = @reference AND [ProductId] = @product AND [Kind] = 6",
        ("@reference", $"Cancellation {operationId:N}"), ("@product", productId));

    private Task<long> CountReturnRestocksAsyncForProduct(Guid productId) => CountAsync(
        "SELECT COUNT(*) FROM [Inventory].[StockLedgerEntries] WHERE [ProductId] = @product AND [Kind] = 6 AND [Reference] LIKE N'Cancellation %'",
        ("@product", productId));

    private Task<long> CountReceiptLinesAsync(Guid operationId) => CountAsync(
        "SELECT COUNT(*) FROM [Inventory].[CancellationRestockReceiptLines] WHERE [OperationId] = @operation",
        ("@operation", operationId));

    private Task<decimal> SumRestockQuantityAsync(Guid operationId, Guid productId) => ScalarAsync(
        "SELECT COALESCE(SUM([Quantity]), 0) FROM [Inventory].[StockLedgerEntries] WHERE [Reference] = @reference AND [ProductId] = @product AND [Kind] = 6",
        ("@reference", $"Cancellation {operationId:N}"), ("@product", productId));

    private Task<decimal> SumReceiptQuantityAsync(Guid operationId, Guid productId) => ScalarAsync(
        "SELECT COALESCE(SUM([Quantity]), 0) FROM [Inventory].[CancellationRestockReceiptLines] WHERE [OperationId] = @operation AND [ProductId] = @product",
        ("@operation", operationId), ("@product", productId));

    private Task<long> CountReceiptsAsync(Guid operationId) => CountAsync(
        "SELECT COUNT(*) FROM [Inventory].[CancellationRestockReceipts] WHERE [OperationId] = @operation",
        ("@operation", operationId));

    private Task<long> CountNotificationsAsync(Guid productId) => CountAsync(
        "SELECT COUNT(*) FROM [Inventory].[OutboxMessages] WHERE [Type] = N'BackInStock' AND [Payload] = @product",
        ("@product", productId.ToString("N")));

    private Task<int> CreateFailingReceiptTriggerAsync() => StatementAsync(
        "CREATE TRIGGER [Inventory].[TR_CancellationRestockTestFail] ON [Inventory].[CancellationRestockReceipts] AFTER INSERT AS BEGIN THROW 51002, 'Injected pre-commit failure for cancellation restock test.', 1; END");

    private Task<int> DropFailingReceiptTriggerAsync() => StatementAsync(
        "DROP TRIGGER [Inventory].[TR_CancellationRestockTestFail]");

    private async Task<decimal> ScalarAsync(string commandText, params (string Name, object? Value)[] parameters)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(commandText, connection);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        var result = await command.ExecuteScalarAsync();
        return result is null or DBNull ? 0m : Convert.ToDecimal(result);
    }

    private async Task<long> CountAsync(string commandText, params (string Name, object? Value)[] parameters) =>
        (long)await ScalarAsync(commandText, parameters);

    private async Task<int> StatementAsync(string commandText, params (string Name, object? Value)[] parameters)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(commandText, connection);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return await command.ExecuteNonQueryAsync();
    }
}
