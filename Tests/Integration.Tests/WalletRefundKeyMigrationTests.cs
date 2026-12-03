using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OnlineShop.Integration.Tests.Infrastructure;
using OnlineShop.Services.Loyalty.Domain.Wallets;
using OnlineShop.Services.Loyalty.Domain.Wallets.Enumerations;
using OnlineShop.Services.Loyalty.Persistence;
using Xunit;
using Xunit.Sdk;

namespace OnlineShop.Integration.Tests;

public sealed class WalletRefundKeyMigrationTests
{
    [Fact]
    public async Task Loyalty_key_length_migration_preserves_an_existing_wallet_movement()
    {
        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_SQL")) ||
            !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_DB")))
            throw SkipException.ForSkip("This migration probe requires the factory's unconfigured, fresh LocalDB path.");

        var connection = new SqlConnectionStringBuilder(TestApiFactory.ConnectionString);
        if (!connection.DataSource.Contains("(localdb)\\MSSQLLocalDB", StringComparison.OrdinalIgnoreCase))
            throw SkipException.ForSkip("This migration probe is LocalDB-only.");

        connection.InitialCatalog = $"OnlineShopLoyaltyUpgrade_{Guid.NewGuid():N}";
        var options = new DbContextOptionsBuilder<LoyaltyDbContext>()
            .UseSqlServer(connection.ConnectionString)
            .Options;
        var ownerId = Guid.NewGuid();
        const decimal amount = 73.25m;
        const string key = "refund:legacy-refund-key";
        const string reference = "refund:legacy-refund-key";
        var createdAt = DateTimeOffset.Parse("2026-11-28T12:00:00+00:00");

        try
        {
            Guid walletId;
            Guid movementId;
            await using (var oldSchema = new LoyaltyDbContext(options))
            {
                var migrator = oldSchema.GetService<IMigrator>();
                await migrator.MigrateAsync("20261128112832_AddLoyaltyModule");

                walletId = Guid.NewGuid();
                movementId = Guid.NewGuid();
                await oldSchema.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO [Loyalty].[WalletAccounts] ([Id], [UserId], [Balance], [Currency], [CreatedAt])
                    VALUES ({walletId}, {ownerId}, {amount}, N'IRR', {createdAt});
                    INSERT INTO [Loyalty].[WalletTransactions]
                        ([Id], [WalletId], [UserId], [Amount], [Kind], [Reason], [Reference], [IdempotencyKey], [CreatedAt])
                    VALUES ({movementId}, {walletId}, {ownerId}, {amount}, {(int)WalletTransactionKind.Refund},
                        N'legacy refund', {reference}, {key}, {createdAt});
                    """);
            }

            await using (var upgrade = new LoyaltyDbContext(options))
                await upgrade.GetService<IMigrator>().MigrateAsync();

            await using var verify = new LoyaltyDbContext(options);
            var persistedWallet = await verify.Set<WalletAccount>().AsNoTracking().SingleAsync(row => row.Id == walletId);
            var persistedMovement = await verify.Set<WalletTransaction>().AsNoTracking()
                .SingleAsync(row => row.Id == movementId);
            Assert.Equal(ownerId, persistedMovement.UserId);
            Assert.Equal(amount, persistedMovement.Amount);
            Assert.Equal(key, persistedMovement.IdempotencyKey);
            Assert.Equal(reference, persistedMovement.Reference);
            Assert.Equal(createdAt, persistedMovement.CreatedAt);
            Assert.Null(persistedMovement.PaymentRefundId);
            Assert.Null(persistedMovement.PaymentRefundAmount);
            Assert.Null(persistedMovement.PaymentRefundCurrency);
            Assert.Null(persistedMovement.Currency);
            Assert.Equal(amount, persistedWallet.Balance);

            var columnLength = await verify.Database.SqlQueryRaw<int>(
                "SELECT CAST([max_length] AS int) AS [Value] FROM sys.columns WHERE [object_id] = OBJECT_ID(N'[Loyalty].[WalletTransactions]') AND [name] = N'IdempotencyKey'")
                .SingleAsync();
            Assert.Equal(270, columnLength); // nvarchar(135), reported in bytes by SQL Server.

            var walletKeyIndexCount = await verify.Database.SqlQueryRaw<int>(
                "SELECT COUNT(*) AS [Value] FROM sys.indexes WHERE [object_id] = OBJECT_ID(N'[Loyalty].[WalletTransactions]') AND [name] = N'IX_WalletTransactions_WalletId_IdempotencyKey' AND [is_unique] = 1")
                .SingleAsync();
            Assert.Equal(1, walletKeyIndexCount);

            var metadataConnection = verify.Database.GetDbConnection();
            await metadataConnection.OpenAsync();
            try
            {
                await using var command = metadataConnection.CreateCommand();
                command.CommandText = """
                    SELECT i.[index_id], i.[is_unique], i.[filter_definition], ic.[key_ordinal], c.[name]
                    FROM sys.indexes AS i
                    INNER JOIN sys.index_columns AS ic
                        ON ic.[object_id] = i.[object_id] AND ic.[index_id] = i.[index_id]
                    INNER JOIN sys.columns AS c
                        ON c.[object_id] = ic.[object_id] AND c.[column_id] = ic.[column_id]
                    WHERE i.[object_id] = OBJECT_ID(N'[Loyalty].[WalletTransactions]')
                        AND i.[has_filter] = 1 AND ic.[key_ordinal] > 0
                    ORDER BY i.[index_id], ic.[key_ordinal];
                    """;
                var indexRows = new List<(int IndexId, bool IsUnique, string? Filter, int Ordinal, string Column)>();
                await using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                        indexRows.Add((reader.GetInt32(0), reader.GetBoolean(1), reader.IsDBNull(2) ? null : reader.GetString(2),
                            Convert.ToInt32(reader.GetValue(3)), reader.GetString(4)));
                }

                var refundIndex = Assert.Single(indexRows.GroupBy(row => row.IndexId)
                    .Select(group => new
                    {
                        IsUnique = group.First().IsUnique,
                        Filter = group.First().Filter,
                        KeyColumns = group.OrderBy(row => row.Ordinal).Select(row => row.Column).ToArray()
                    }), index => index.KeyColumns.SequenceEqual(new[] { "PaymentRefundId" }, StringComparer.Ordinal));
                Assert.True(refundIndex.IsUnique);
                Assert.Equal("PAYMENTREFUNDIDISNOTNULL", new string((refundIndex.Filter ?? string.Empty)
                    .Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray()));
            }
            finally
            {
                await metadataConnection.CloseAsync();
            }
        }
        finally
        {
            await using var cleanup = new LoyaltyDbContext(options);
            await cleanup.Database.EnsureDeletedAsync();
        }
    }
}
