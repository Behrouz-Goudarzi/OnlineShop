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
            Assert.Equal(amount, persistedWallet.Balance);

            var columnLength = await verify.Database.SqlQueryRaw<int>(
                "SELECT CAST([max_length] AS int) AS [Value] FROM sys.columns WHERE [object_id] = OBJECT_ID(N'[Loyalty].[WalletTransactions]') AND [name] = N'IdempotencyKey'")
                .SingleAsync();
            Assert.Equal(270, columnLength); // nvarchar(135), reported in bytes by SQL Server.

            var uniqueIndexCount = await verify.Database.SqlQueryRaw<int>(
                "SELECT COUNT(*) AS [Value] FROM sys.indexes WHERE [object_id] = OBJECT_ID(N'[Loyalty].[WalletTransactions]') AND [name] = N'IX_WalletTransactions_WalletId_IdempotencyKey' AND [is_unique] = 1")
                .SingleAsync();
            Assert.Equal(1, uniqueIndexCount);
        }
        finally
        {
            await using var cleanup = new LoyaltyDbContext(options);
            await cleanup.Database.EnsureDeletedAsync();
        }
    }
}
