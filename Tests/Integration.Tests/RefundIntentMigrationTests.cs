using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OnlineShop.Integration.Tests.Infrastructure;
using OnlineShop.Services.Payments.Domain.Refunds;
using OnlineShop.Services.Payments.Domain.Refunds.Enumerations;
using OnlineShop.Services.Payments.Domain.Refunds.StronglyTypeds;
using OnlineShop.Services.Payments.Persistence;
using Xunit;
using Xunit.Sdk;

namespace OnlineShop.Integration.Tests;

public sealed class RefundIntentMigrationTests
{
    [Fact]
    public async Task Intent_snapshot_migration_preserves_legacy_refund_without_inventing_snapshots()
    {
        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_SQL"))
            || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_DB")))
            throw SkipException.ForSkip("This migration probe requires the factory's unconfigured, fresh LocalDB path.");

        var connection = new SqlConnectionStringBuilder(TestApiFactory.ConnectionString);
        if (!connection.DataSource.Contains("(localdb)\\MSSQLLocalDB", StringComparison.OrdinalIgnoreCase))
            throw SkipException.ForSkip("This migration probe is LocalDB-only.");
        connection.InitialCatalog = $"OnlineShopRefundUpgrade_{Guid.NewGuid():N}";
        var options = new DbContextOptionsBuilder<PaymentsDbContext>().UseSqlServer(connection.ConnectionString).Options;
        var id = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        const decimal amount = 73.25m;
        const string key = "legacy-refund-intent-snapshot";
        const string currency = "IRR";
        var createdAt = DateTimeOffset.Parse("2026-11-28T12:00:00+00:00");

        try
        {
            await using (var oldSchema = new PaymentsDbContext(options))
            {
                var migrator = oldSchema.GetService<IMigrator>();
                await migrator.MigrateAsync("20261128075238_MapRefundCreatedAt");
                await oldSchema.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO [Payments].[Refunds]
                        ([Id], [OrderId], [PaymentTransactionId], [Amount], [Currency], [Destination], [Reason],
                         [IdempotencyKey], [CompletedAt], [Reference], [FailureReason], [Status], [CreatedAt])
                    VALUES
                        ({id}, {orderId}, NULL, {amount}, {currency}, {(int)RefundDestination.Wallet},
                         N'legacy request', {key}, NULL, NULL, NULL, {(int)RefundStatus.Requested}, {createdAt});
                    """);
            }

            await using (var upgraded = new PaymentsDbContext(options))
                await upgraded.GetService<IMigrator>().MigrateAsync();

            await using var verify = new PaymentsDbContext(options);
            var legacy = await verify.Set<Refund>().AsNoTracking().SingleAsync(item => item.Id == RefundId.From(id));
            Assert.Equal(orderId, legacy.OrderId);
            Assert.Equal(amount, legacy.Amount);
            Assert.Equal(currency, legacy.Currency);
            Assert.Equal(key, legacy.IdempotencyKey);
            Assert.Equal(RefundStatus.Requested, legacy.Status);
            Assert.Null(legacy.RecipientId);
            Assert.Null(legacy.RequestedDestination);
            Assert.Equal(createdAt, legacy.CreatedAt);
        }
        finally
        {
            await using var cleanup = new PaymentsDbContext(options);
            await cleanup.Database.EnsureDeletedAsync();
        }
    }
}
