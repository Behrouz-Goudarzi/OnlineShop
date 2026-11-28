using Microsoft.Data.SqlClient;

namespace OnlineShop.Integration.Tests.Infrastructure;

/// <summary>
/// §13: a parallel test must assert the database state, not only the HTTP status. These helpers read
/// the test database directly, so "20 buyers raced for the last unit" is checked against the ledger
/// the shop actually keeps rather than against the answer the API chose to give.
/// </summary>
public static class Sql
{
    public static async Task<decimal> ScalarAsync(string commandText,
        params (string Name, object? Value)[] parameters)
    {
        await using var connection = new SqlConnection(TestApiFactory.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(commandText, connection);
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        var result = await command.ExecuteScalarAsync();
        return result is null or DBNull ? 0m : Convert.ToDecimal(result);
    }

    public static async Task<long> CountAsync(string commandText, params (string Name, object? Value)[] parameters) =>
        (long)await ScalarAsync(commandText, parameters);

    public static async Task<int> StatementAsync(string commandText,
        params (string Name, object? Value)[] parameters)
    {
        await using var connection = new SqlConnection(TestApiFactory.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(commandText, connection);
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return await command.ExecuteNonQueryAsync();
    }

    public static Task<decimal> OnHandAsync(Guid productId) =>
        ScalarAsync(
            """
            SELECT COALESCE(SUM(CASE WHEN [IsInbound] = 1 THEN [Quantity] ELSE -[Quantity] END), 0)
            FROM [Inventory].[StockLedgerEntries] WHERE [ProductId] = @product
            """,
            ("@product", productId));

    public static Task<decimal> ReservedAsync(Guid productId) =>
        ScalarAsync(
            """
            SELECT COALESCE(SUM([Quantity]), 0)
            FROM [Inventory].[StockReservations]
            WHERE [ProductId] = @product AND [Status] = 1 AND [ExpiresAt] > SYSDATETIMEOFFSET()
            """,
            ("@product", productId));
}
