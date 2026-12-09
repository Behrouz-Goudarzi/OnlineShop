using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

public sealed class InventoryPurchaseReceiptIntegrationTests
{
    [LocalDbMigrationFact]
    public async Task Purchase_receipt_state_guards_preserve_stock_and_receive_is_atomic()
    {
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_SQL")));
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_DB")));

        var databaseName = $"OnlineShopTests_{Guid.NewGuid():N}";
        using var factory = new TestApiFactory(databaseName);
        var connectionString = factory.InstanceConnectionString;
        await AssertFreshLocalDatabaseAsync(databaseName, connectionString);

        using var anonymousClient = factory.CreateClient();
        using (var warmup = await anonymousClient.GetAsync("/api/catalog/categories"))
            await warmup.ExpectAsync(HttpStatusCode.OK, "start the API against the disposable LocalDB");
        using var login = await anonymousClient.PostAsJsonAsync("/api/auth/login/backoffice",
            new { email = "warehouse@onlineshop.local", password = "Aa@123456" });
        await login.ExpectAsync(HttpStatusCode.OK, "log in as the warehouse test user");
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));
        using var warehouseClient = factory.CreateClient();
        var warehouse = new Session(warehouseClient, token);

        var locationId = await TestData.CreateLocationAsync(warehouse);
        using var supplierResponse = await warehouse.PostJsonAsync("/api/inventory/suppliers",
            new { name = $"OS-165 Supplier {Guid.NewGuid():N}", kind = "Wholesaler" });
        await supplierResponse.ExpectAsync(HttpStatusCode.Created, "create the test supplier");
        var supplierId = (await supplierResponse.JsonAsync()).GetProperty("value").GetGuid();

        var firstProduct = Guid.NewGuid();
        var secondProduct = Guid.NewGuid();
        var receivedReceipt = await CreateReceiptAsync(warehouse, supplierId, locationId,
            $"OS-165-INV-TEST-001-{Guid.NewGuid():N}",
            [(firstProduct, 10m), (secondProduct, 10m)]);

        Assert.Equal(0m, await OnHandAsync(connectionString, firstProduct, locationId));
        Assert.Equal(0m, await OnHandAsync(connectionString, secondProduct, locationId));
        using (var receive = await warehouse.PostJsonAsync(
                   $"/api/inventory/purchase-receipts/{receivedReceipt}/receive", new { }))
            await receive.ExpectAsync(HttpStatusCode.OK, "receive the draft purchase receipt");

        Assert.Equal(10m, await OnHandAsync(connectionString, firstProduct, locationId));
        Assert.Equal(10m, await OnHandAsync(connectionString, secondProduct, locationId));
        Assert.Equal(1L, await PurchaseMovementCountAsync(connectionString, firstProduct, locationId));
        Assert.Equal(1L, await PurchaseMovementCountAsync(connectionString, secondProduct, locationId));
        Assert.Equal(2, await ReceiptStatusAsync(connectionString, receivedReceipt));

        using (var repeatedReceive = await warehouse.PostJsonAsync(
                   $"/api/inventory/purchase-receipts/{receivedReceipt}/receive", new { }))
            await repeatedReceive.ExpectAsync(HttpStatusCode.Conflict, "reject a repeated receive");
        using (var cancelReceived = await warehouse.PostJsonAsync(
                   $"/api/inventory/purchase-receipts/{receivedReceipt}/cancel", new { }))
            await cancelReceived.ExpectAsync(HttpStatusCode.Conflict, "reject cancellation of a received receipt");
        Assert.Equal(10m, await OnHandAsync(connectionString, firstProduct, locationId));
        Assert.Equal(10m, await OnHandAsync(connectionString, secondProduct, locationId));
        Assert.Equal(1L, await PurchaseMovementCountAsync(connectionString, firstProduct, locationId));
        Assert.Equal(1L, await PurchaseMovementCountAsync(connectionString, secondProduct, locationId));

        var cancelledReceipt = await CreateReceiptAsync(warehouse, supplierId, locationId,
            $"OS-165-CANCEL-TEST-{Guid.NewGuid():N}", []);
        using (var cancel = await warehouse.PostJsonAsync(
                   $"/api/inventory/purchase-receipts/{cancelledReceipt}/cancel", new { }))
            await cancel.ExpectAsync(HttpStatusCode.OK, "cancel a draft receipt");
        using (var repeatedCancel = await warehouse.PostJsonAsync(
                   $"/api/inventory/purchase-receipts/{cancelledReceipt}/cancel", new { }))
            await repeatedCancel.ExpectAsync(HttpStatusCode.Conflict, "reject a repeated cancellation");
        Assert.Equal(3, await ReceiptStatusAsync(connectionString, cancelledReceipt));
        Assert.Equal(10m, await OnHandAsync(connectionString, firstProduct, locationId));
        Assert.Equal(10m, await OnHandAsync(connectionString, secondProduct, locationId));

        var rollbackProduct = Guid.NewGuid();
        await ExecuteAsync(connectionString,
            "INSERT INTO [Inventory].[BackInStockSubscriptions] ([Id], [ProductId], [Email], [CreatedAt], [NotifiedAt]) " +
            "VALUES (@id, @product, @email, SYSDATETIMEOFFSET(), NULL)",
            ("@id", Guid.NewGuid()), ("@product", rollbackProduct),
            ("@email", $"{Guid.NewGuid():N}@example.test"));
        var rollbackReceipt = await CreateReceiptAsync(warehouse, supplierId, locationId,
            $"OS-165-ROLLBACK-TEST-{Guid.NewGuid():N}", [(rollbackProduct, 10m)]);
        const string createFailureTrigger =
            "CREATE TRIGGER [Inventory].[TR_OS165_ReceiveFail] ON [Inventory].[StockLedgerEntries] " +
            "AFTER INSERT AS BEGIN THROW 51002, 'OS-165 injected ledger failure.', 1; END";
        await ExecuteAsync(connectionString, createFailureTrigger);
        try
        {
            using var failedReceive = await warehouse.PostJsonAsync(
                $"/api/inventory/purchase-receipts/{rollbackReceipt}/receive", new { });
            await failedReceive.ExpectAsync(HttpStatusCode.InternalServerError,
                "return an error when the ledger insert fails");
        }
        finally
        {
            await ExecuteAsync(connectionString, "DROP TRIGGER [Inventory].[TR_OS165_ReceiveFail]");
        }

        Assert.Equal(1, await ReceiptStatusAsync(connectionString, rollbackReceipt));
        Assert.Equal(0m, await OnHandAsync(connectionString, rollbackProduct, locationId));
        Assert.Equal(0L, await PurchaseMovementCountAsync(connectionString, rollbackProduct, locationId));
        Assert.Equal(0L, await OutboxCountAsync(connectionString, rollbackProduct));
    }

    private static async Task<Guid> CreateReceiptAsync(Session warehouse, Guid supplierId, Guid locationId,
        string invoiceNumber, IReadOnlyCollection<(Guid ProductId, decimal Quantity)> lines)
    {
        using var create = await warehouse.PostJsonAsync("/api/inventory/purchase-receipts", new
        {
            supplierId,
            destinationLocationId = locationId,
            invoiceNumber,
            purchasedAt = DateTimeOffset.UtcNow.AddDays(-1)
        });
        await create.ExpectAsync(HttpStatusCode.Created, "create a purchase receipt");
        var receiptId = (await create.JsonAsync()).GetProperty("value").GetGuid();

        foreach (var (productId, quantity) in lines)
        {
            using var addLine = await warehouse.PostJsonAsync(
                $"/api/inventory/purchase-receipts/{receiptId}/lines",
                new { productId, quantity, unitCost = 100m, currency = "IRR" });
            await addLine.ExpectAsync(HttpStatusCode.OK, "add a purchase receipt line");
        }

        return receiptId;
    }

    private static async Task AssertFreshLocalDatabaseAsync(string database, string connectionString)
    {
        Assert.Matches("^OnlineShopTests_[0-9a-f]{32}$", database);
        var masterConnection = new SqlConnectionStringBuilder(connectionString) { InitialCatalog = "master" };
        Assert.Contains("(localdb)\\MSSQLLocalDB", masterConnection.DataSource,
            StringComparison.OrdinalIgnoreCase);
        await using var connection = new SqlConnection(masterConnection.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("SELECT DB_ID(@database)", connection);
        command.Parameters.AddWithValue("@database", database);
        var existing = await command.ExecuteScalarAsync();
        Assert.True(existing is null or DBNull,
            $"Refusing to migrate non-fresh LocalDB database '{database}'.");
    }

    private static Task<decimal> OnHandAsync(string connectionString, Guid productId, Guid locationId) =>
        ScalarAsync<decimal>(connectionString,
            "SELECT COALESCE(SUM(CASE WHEN [IsInbound] = 1 THEN [Quantity] ELSE -[Quantity] END), 0) " +
            "FROM [Inventory].[StockLedgerEntries] WHERE [ProductId] = @product AND [LocationId] = @location",
            ("@product", productId), ("@location", locationId));

    private static Task<long> PurchaseMovementCountAsync(string connectionString, Guid productId, Guid locationId) =>
        ScalarAsync<long>(connectionString,
            "SELECT COUNT(*) FROM [Inventory].[StockLedgerEntries] " +
            "WHERE [ProductId] = @product AND [LocationId] = @location AND [Kind] = 1",
            ("@product", productId), ("@location", locationId));

    private static Task<int> ReceiptStatusAsync(string connectionString, Guid receiptId) =>
        ScalarAsync<int>(connectionString,
            "SELECT [Status] FROM [Inventory].[PurchaseReceipts] WHERE [Id] = @receipt",
            ("@receipt", receiptId));

    private static Task<long> OutboxCountAsync(string connectionString, Guid productId) =>
        ScalarAsync<long>(connectionString,
            "SELECT COUNT(*) FROM [Inventory].[OutboxMessages] WHERE [Type] = N'BackInStock' AND [Payload] = @payload",
            ("@payload", productId.ToString("N")));

    private static async Task<T> ScalarAsync<T>(string connectionString, string commandText,
        params (string Name, object? Value)[] parameters)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(commandText, connection);
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        var result = await command.ExecuteScalarAsync();
        return result is null or DBNull ? default! : (T)Convert.ChangeType(result, typeof(T));
    }

    private static async Task<int> ExecuteAsync(string connectionString, string commandText,
        params (string Name, object? Value)[] parameters)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(commandText, connection);
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return await command.ExecuteNonQueryAsync();
    }
}
