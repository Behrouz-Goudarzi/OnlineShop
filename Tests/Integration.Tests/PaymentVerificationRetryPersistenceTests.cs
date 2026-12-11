using System.Collections.Concurrent;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OnlineShop.Integration.Tests.Infrastructure;
using OnlineShop.Services.Payments;
using OnlineShop.Services.Payments.Domain.Transactions;
using OnlineShop.Services.Payments.Domain.Transactions.Enumerations;
using OnlineShop.Services.Payments.Domain.Transactions.StronglyTypeds;
using OnlineShop.Services.Payments.Domain.Channels.StronglyTypeds;
using OnlineShop.Services.Payments.Domain.Refunds;
using OnlineShop.Services.Payments.Features.Verification;
using OnlineShop.Services.Payments.Infrastructure;
using OnlineShop.Services.Payments.Persistence;
using OnlineShop.Services.Loyalty.Persistence;
using OnlineShop.Services.Orders.Persistence;
using OnlineShop.Shared.Contracts;
using Xunit;

namespace OnlineShop.Integration.Tests;

public sealed class PaymentVerificationRetryPersistenceTests
{
    [LocalDbMigrationFact]
    public async Task Settled_order_wallet_refund_keeps_payment_amount_and_accounting_evidence_linked()
    {
        using var factory = new SettlementRefundApiFactory();
        using var anonymousClient = factory.CreateClient();
        using var warmup = await anonymousClient.GetAsync("/api/catalog/categories");
        Assert.True(warmup.IsSuccessStatusCode, await warmup.Content.ReadAsStringAsync());

        var backOffice = await LoginAsync(factory, "admin@onlineshop.local", backOffice: true);
        var warehouse = await LoginAsync(factory, "warehouse@onlineshop.local", backOffice: true);
        var customer = await LoginAsync(factory, $"settlement-{Guid.NewGuid():N}@onlineshop.local", backOffice: false,
            register: true);
        await TestData.EnsureSalesAccountsAsync(backOffice);
        var channelId = await TestData.CreatePaymentChannelAsync(backOffice);
        var locationId = await TestData.CreateLocationAsync(warehouse);
        var productId = await TestData.CreateSellableProductAsync(backOffice, warehouse, locationId,
            price: 1_500_000m, stock: 5);
        var delivery = await TestData.CreateDeliveryAsync(backOffice, "تهران");
        var (placed, orderId) = await TestData.PlaceOrderAsync(customer, productId, 1,
            delivery.ZoneId, delivery.MethodId);
        await placed.ExpectAsync(System.Net.HttpStatusCode.Created, "place an order for settlement and refund");

        var (token, signature) = await TestData.StartPaymentAsync(customer, orderId, channelId);
        var payment = await PaymentForTokenAsync(factory, token);
        var callback = await TestData.ConfirmPaymentAsync(customer, token, signature);
        await callback.ExpectAsync(System.Net.HttpStatusCode.OK, "settle the order through the payment callback");

        Guid refundId;
        decimal paidAmount;
        string paidCurrency;
        decimal orderAmount;
        string orderCurrency;
        await using (var settledScope = factory.Services.CreateAsyncScope())
        {
            var payments = settledScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var settledPayment = await payments.Set<PaymentTransaction>().AsNoTracking()
                .SingleAsync(item => item.Id == payment.Id);
            Assert.Equal(PaymentTransactionStatus.Succeeded, settledPayment.Status);

            var orders = settledScope.ServiceProvider.GetRequiredService<OrdersDbContext>();
            var order = await orders.Set<OnlineShop.Services.Orders.Domain.Orders.Order>().AsNoTracking()
                .Include(item => item.Lines)
                .SingleAsync(item => item.Id == new OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds.OrderId(orderId));
            Assert.Equal(payment.Id.Value, order.SettledPaymentTransactionId);
            Assert.Equal(order.Currency.Code == "TOM" ? order.Total * 10m : order.Total, settledPayment.Amount);
            Assert.Equal("IRR", settledPayment.Currency);
            orderAmount = order.Total;
            orderCurrency = order.Currency.Code;
            paidAmount = settledPayment.Amount;
            paidCurrency = settledPayment.Currency;
        }

        using var refundResponse = await backOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, amount = paidAmount, currency = paidCurrency, destination = "Wallet", reason = "OS-116 integration" },
            $"os-116-{Guid.NewGuid():N}");
        await refundResponse.ExpectAsync(System.Net.HttpStatusCode.OK, "refund the settled payment to the wallet");
        using var refundJson = System.Text.Json.JsonDocument.Parse(await refundResponse.Content.ReadAsStringAsync());
        refundId = refundJson.RootElement.GetProperty("id").GetGuid();
        Assert.Equal(paidAmount, refundJson.RootElement.GetProperty("amount").GetDecimal());
        Assert.Equal(paidCurrency, refundJson.RootElement.GetProperty("currency").GetString());
        Assert.Equal("Succeeded", refundJson.RootElement.GetProperty("status").GetString());

        await using (var evidenceScope = factory.Services.CreateAsyncScope())
        {
            var payments = evidenceScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var settledPayment = await payments.Set<PaymentTransaction>().AsNoTracking()
                .SingleAsync(item => item.Id == payment.Id);
            var refund = await payments.Set<Refund>().AsNoTracking().SingleAsync(item =>
                item.Id == OnlineShop.Services.Payments.Domain.Refunds.StronglyTypeds.RefundId.From(refundId));
            Assert.Equal(settledPayment.Id.Value, refund.PaymentTransactionId);
            Assert.Equal(settledPayment.Amount, refund.Amount);
            Assert.Equal(settledPayment.Currency, refund.Currency);

            var loyalty = evidenceScope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
            var walletCredit = await loyalty.Set<OnlineShop.Services.Loyalty.Domain.Wallets.WalletTransaction>()
                .AsNoTracking().SingleAsync(item => item.PaymentRefundId == refundId);
            Assert.Equal(refund.Amount, walletCredit.PaymentRefundAmount);
            Assert.Equal(refund.Currency, walletCredit.PaymentRefundCurrency);
            Assert.Equal(walletCredit.Currency switch
            {
                "IRR" => refund.Amount,
                "TOM" => refund.Amount / 10m,
                _ => throw new Xunit.Sdk.XunitException($"Unexpected wallet currency: {walletCredit.Currency}")
            }, walletCredit.Amount);

            await using var connection = new SqlConnection(factory.InstanceConnectionString);
            await connection.OpenAsync();
            await using var invoiceCommand = new SqlCommand(
                "SELECT [Id], [Total], [Currency] FROM [Accounting].[Invoices] WHERE [OrderId] = @order AND [Kind] = 1",
                connection);
            invoiceCommand.Parameters.AddWithValue("@order", orderId);
            await using var invoiceReader = await invoiceCommand.ExecuteReaderAsync();
            Assert.True(await invoiceReader.ReadAsync(), "settlement should issue a sales invoice");
            var invoiceId = invoiceReader.GetGuid(0);
            Assert.Equal(orderAmount, invoiceReader.GetDecimal(1));
            Assert.Equal(orderCurrency, invoiceReader.GetString(2));
            await invoiceReader.CloseAsync();

            await using var journalCommand = new SqlCommand("""
                SELECT entry.[Status],
                    COALESCE(SUM(line.[Debit]), 0),
                    COALESCE(SUM(line.[Credit]), 0)
                FROM [Accounting].[JournalEntries] entry
                LEFT JOIN [Accounting].[JournalLines] line ON line.[JournalEntryId] = entry.[Id]
                WHERE entry.[Source] = N'invoice' AND entry.[SourceId] = @invoice
                GROUP BY entry.[Status]
                """, connection);
            journalCommand.Parameters.AddWithValue("@invoice", invoiceId);
            await using var journalReader = await journalCommand.ExecuteReaderAsync();
            Assert.True(await journalReader.ReadAsync(), "the sales invoice should have a journal entry");
            Assert.Equal(2, journalReader.GetInt32(0)); // Posted
            Assert.Equal(journalReader.GetDecimal(1), journalReader.GetDecimal(2));
        }
    }

    [LocalDbMigrationFact]
    public async Task Worker_logs_the_settlement_gap_when_payment_result_write_fails_after_orders_commit()
    {
        var logCapture = new CapturingLoggerProvider();
        var settler = new CommittingOrderPaymentSettler();
        var databaseName = $"OnlineShopRetry_{Guid.NewGuid():N}";
        var factory = new RetryPersistenceApiFactory(new SuccessfulVerificationGateway(), settler, logCapture,
            databaseName);
        var triggerName = $"TR_OS159_{Guid.NewGuid():N}";
        var triggerInstalled = false;
        try
        {
            using var client = factory.CreateClient();
            var login = await client.PostAsJsonAsync("/api/auth/login/backoffice",
                new { email = "admin@onlineshop.local", password = "Aa@123456" });
            Assert.True(login.IsSuccessStatusCode, await login.Content.ReadAsStringAsync());
            var loginBody = await login.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
            var staff = new Session(factory.CreateClient(), loginBody.GetProperty("accessToken").GetString());
            var channelId = await TestData.CreatePaymentChannelAsync(staff);
            var paymentId = await CreatePendingPaymentAsync(factory, channelId);
            var orderId = await PaymentOrderIdAsync(factory, paymentId);
            await InstallPaymentSuccessFailureTriggerAsync(factory, triggerName);
            triggerInstalled = true;

            await using (var workerScope = factory.Services.CreateAsyncScope())
            {
                var services = workerScope.ServiceProvider;
                await Assert.ThrowsAsync<DbUpdateException>(() => PaymentVerificationWorker.VerifyPendingAsync(
                    services, new PaymentsOptions { VerifyAfterMinutes = 1, AbandonAfterMinutes = 10 },
                    CancellationToken.None));
            }


            Assert.Contains(paymentId, settler.CommittedPaymentIds);
            Assert.True(logCapture.Entries.Count > 0,
                $"No logs were captured. Settled payment ids: {string.Join(",", settler.CommittedPaymentIds)}");
            var workerWarning = Assert.Single(logCapture.Entries, entry => entry.Level == LogLevel.Warning
                && Equals(entry.Properties.GetValueOrDefault("SettlementGap"), "orders-committed-payment-pending")
                && Equals(entry.Properties.GetValueOrDefault("PaymentTransactionId"), paymentId));
            Assert.Equal(orderId, workerWarning.Properties["OrderId"]);

            var callbackPaymentId = await CreatePendingPaymentAsync(factory, channelId);
            var callbackOrderId = await PaymentOrderIdAsync(factory, callbackPaymentId);
            var callbackToken = $"retry-{callbackPaymentId:N}";
            using var callback = await client.PostAsJsonAsync("/api/payments/callback",
                new { token = callbackToken, status = "success", signature = "valid-signature" });
            Assert.Equal(System.Net.HttpStatusCode.InternalServerError, callback.StatusCode);
            Assert.Contains(callbackPaymentId, settler.CommittedPaymentIds);
            var callbackWarning = Assert.Single(logCapture.Entries, entry => entry.Level == LogLevel.Warning
                && Equals(entry.Properties.GetValueOrDefault("SettlementGap"), "orders-committed-payment-pending")
                && Equals(entry.Properties.GetValueOrDefault("PaymentTransactionId"), callbackPaymentId));
            Assert.Equal(callbackOrderId, callbackWarning.Properties["OrderId"]);

            await using var persistedScope = factory.Services.CreateAsyncScope();
            var persistedDb = persistedScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            Assert.Equal(PaymentTransactionStatus.Pending, await persistedDb.Set<PaymentTransaction>().AsNoTracking()
                .Where(transaction => transaction.Id == PaymentTransactionId.From(paymentId))
                .Select(transaction => transaction.Status).SingleAsync());
            Assert.Equal(PaymentTransactionStatus.Pending, await persistedDb.Set<PaymentTransaction>().AsNoTracking()
                .Where(transaction => transaction.Id == PaymentTransactionId.From(callbackPaymentId))
                .Select(transaction => transaction.Status).SingleAsync());
        }
        finally
        {
            try
            {
                if (triggerInstalled)
                    await DropPaymentSuccessFailureTriggerAsync(factory, triggerName);
            }
            finally
            {
                factory.Dispose();
                await DropDatabaseAsync(factory.InstanceDatabase);
                logCapture.Dispose();
            }
        }
    }

    [LocalDbMigrationFact]
    public async Task Transient_verification_retries_are_persisted_atomically_in_an_isolated_database()
    {
        var gateway = new TransientVerificationGateway();
        using var factory = new RetryPersistenceApiFactory(gateway);
        using var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login/backoffice",
            new { email = "admin@onlineshop.local", password = "Aa@123456" });
        Assert.True(login.IsSuccessStatusCode, await login.Content.ReadAsStringAsync());
        var loginBody = await login.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var staff = new Session(factory.CreateClient(), loginBody.GetProperty("accessToken").GetString());
        var channelId = await TestData.CreatePaymentChannelAsync(staff);

        var paymentId = await CreatePendingPaymentAsync(factory, channelId);
        var retryDelays = new[] { TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(4) };
        for (var attempt = 0; attempt < 4; attempt++)
        {
            if (attempt > 0)
            {
                await using var makeDueScope = factory.Services.CreateAsyncScope();
                var makeDueDb = makeDueScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
                await makeDueDb.Set<PaymentTransaction>()
                    .Where(transaction => transaction.Id == PaymentTransactionId.From(paymentId))
                    .ExecuteUpdateAsync(update => update.SetProperty(transaction => transaction.NextVerificationAtUtc,
                        DateTimeOffset.UtcNow.AddSeconds(-1)));
            }

            await using var workerScope = factory.Services.CreateAsyncScope();
            var services = workerScope.ServiceProvider;
            var touched = await PaymentVerificationWorker.VerifyPendingAsync(services,
                services.GetRequiredService<IOptions<PaymentsOptions>>().Value, CancellationToken.None);
            Assert.Equal(0, touched);

            await using var reloadScope = factory.Services.CreateAsyncScope();
            var persisted = await reloadScope.ServiceProvider.GetRequiredService<PaymentsDbContext>()
                .Set<PaymentTransaction>().AsNoTracking()
                .SingleAsync(transaction => transaction.Id == PaymentTransactionId.From(paymentId));
            var refundExists = await reloadScope.ServiceProvider.GetRequiredService<PaymentsDbContext>()
                .Set<Refund>().AsNoTracking().AnyAsync(refund => refund.PaymentTransactionId == paymentId);
            Assert.Equal(PaymentTransactionStatus.Pending, persisted.Status);
            Assert.False(refundExists);
            Assert.Equal(attempt == 0 ? 0 : attempt, persisted.CompletedVerificationRetries);
            Assert.Equal(attempt == 3, persisted.RequiresManualVerification);
            if (attempt < 3)
            {
                var callFinishedAt = gateway.CallFinishedAtUtc[attempt];
                Assert.NotNull(persisted.NextVerificationAtUtc);
                Assert.InRange((persisted.NextVerificationAtUtc!.Value - callFinishedAt - retryDelays[attempt])
                    .TotalMilliseconds, 0, 3000);
            }
            else
                Assert.Null(persisted.NextVerificationAtUtc);
        }
        Assert.Equal(4, gateway.CallFinishedAtUtc.Count);

        var racePaymentId = await CreatePendingPaymentAsync(factory, channelId);
        PaymentTransaction candidate;
        await using (var snapshotScope = factory.Services.CreateAsyncScope())
        {
            var db = snapshotScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            candidate = await db.Set<PaymentTransaction>().AsNoTracking()
                .SingleAsync(transaction => transaction.Id == PaymentTransactionId.From(racePaymentId));
        }

        var firstFailureAt = new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);
        var writerTasks = new[]
        {
            RecordFromSeparateScopeAsync(factory, candidate, firstFailureAt),
            RecordFromSeparateScopeAsync(factory, candidate, firstFailureAt.AddSeconds(1))
        };
        var writerResults = await Task.WhenAll(writerTasks);
        Assert.Equal(1, writerResults.Sum());

        await using (var forceDueScope = factory.Services.CreateAsyncScope())
        {
            var db = forceDueScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            await db.Set<PaymentTransaction>()
                .Where(transaction => transaction.Id == PaymentTransactionId.From(racePaymentId))
                .ExecuteUpdateAsync(update => update.SetProperty(transaction => transaction.NextVerificationAtUtc,
                    new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.Zero)));
        }
        await using (var staleWriterScope = factory.Services.CreateAsyncScope())
        {
            var db = staleWriterScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            Assert.Equal(0, await PaymentVerificationWorker.RecordTransientFailureAsync(db, candidate,
                firstFailureAt.AddMinutes(10), CancellationToken.None));
        }
        await using (var verifyStaleScope = factory.Services.CreateAsyncScope())
        {
            var persisted = await verifyStaleScope.ServiceProvider.GetRequiredService<PaymentsDbContext>()
                .Set<PaymentTransaction>().AsNoTracking()
                .SingleAsync(transaction => transaction.Id == PaymentTransactionId.From(racePaymentId));
            Assert.Equal(0, persisted.CompletedVerificationRetries);
            Assert.Equal(new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.Zero), persisted.NextVerificationAtUtc);
        }

        var changedStatusId = await CreatePendingPaymentAsync(factory, channelId);
        PaymentTransaction changedStatusCandidate;
        await using (var readScope = factory.Services.CreateAsyncScope())
        {
            var db = readScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            changedStatusCandidate = await db.Set<PaymentTransaction>().AsNoTracking()
                .SingleAsync(transaction => transaction.Id == PaymentTransactionId.From(changedStatusId));
        }
        await using (var changeScope = factory.Services.CreateAsyncScope())
        {
            var db = changeScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var transaction = await db.Set<PaymentTransaction>()
                .SingleAsync(item => item.Id == PaymentTransactionId.From(changedStatusId));
            transaction.Fail("changed after candidate selection", DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
        }
        await using (var staleScope = factory.Services.CreateAsyncScope())
        {
            var db = staleScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            Assert.Equal(0, await PaymentVerificationWorker.RecordTransientFailureAsync(db, changedStatusCandidate,
                firstFailureAt, CancellationToken.None));
        }
        await using (var verifyChangedScope = factory.Services.CreateAsyncScope())
        {
            var persisted = await verifyChangedScope.ServiceProvider.GetRequiredService<PaymentsDbContext>()
                .Set<PaymentTransaction>().AsNoTracking()
                .SingleAsync(transaction => transaction.Id == PaymentTransactionId.From(changedStatusId));
            Assert.Equal(PaymentTransactionStatus.Failed, persisted.Status);
            Assert.Equal(0, persisted.CompletedVerificationRetries);
            Assert.Null(persisted.NextVerificationAtUtc);
            Assert.False(persisted.RequiresManualVerification);
        }

        var manualId = await CreatePendingPaymentAsync(factory, channelId);
        PaymentTransaction manualCandidate;
        await using (var readScope = factory.Services.CreateAsyncScope())
        {
            var db = readScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            manualCandidate = await db.Set<PaymentTransaction>().AsNoTracking()
                .SingleAsync(transaction => transaction.Id == PaymentTransactionId.From(manualId));
        }
        await using (var markManualScope = factory.Services.CreateAsyncScope())
        {
            var db = markManualScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            await db.Set<PaymentTransaction>().Where(transaction => transaction.Id == PaymentTransactionId.From(manualId))
                .ExecuteUpdateAsync(update => update.SetProperty(transaction => transaction.RequiresManualVerification, true));
        }
        await using (var manualWriterScope = factory.Services.CreateAsyncScope())
        {
            var db = manualWriterScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            Assert.Equal(0, await PaymentVerificationWorker.RecordTransientFailureAsync(db, manualCandidate,
                firstFailureAt, CancellationToken.None));
        }
        await using (var verifyManualScope = factory.Services.CreateAsyncScope())
        {
            var persisted = await verifyManualScope.ServiceProvider.GetRequiredService<PaymentsDbContext>()
                .Set<PaymentTransaction>().AsNoTracking()
                .SingleAsync(transaction => transaction.Id == PaymentTransactionId.From(manualId));
            Assert.Equal(PaymentTransactionStatus.Pending, persisted.Status);
            Assert.Equal(0, persisted.CompletedVerificationRetries);
            Assert.Null(persisted.NextVerificationAtUtc);
            Assert.True(persisted.RequiresManualVerification);
        }
    }

    [LocalDbMigrationFact]
    public async Task A_known_gateway_result_is_committed_after_the_request_cancellation_token_is_cancelled()
    {
        using var cancellation = new CancellationTokenSource();
        var gateway = new CancelAfterKnownVerificationGateway(cancellation);
        using var factory = new RetryPersistenceApiFactory(gateway);
        using var client = factory.CreateClient();
        var channelId = Guid.NewGuid();
        var firstPaymentId = Guid.NewGuid();
        var secondPaymentId = Guid.NewGuid();
        var firstOrderId = Guid.NewGuid();
        var secondOrderId = Guid.NewGuid();
        var firstToken = $"cancel-result-{firstPaymentId:N}";
        var secondToken = $"cancel-result-{secondPaymentId:N}";
        await using (var seedScope = factory.Services.CreateAsyncScope())
        {
            var db = seedScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            foreach (var item in new[]
            {
                (PaymentId: firstPaymentId, OrderId: firstOrderId, Token: firstToken,
                    CreatedAt: DateTimeOffset.UtcNow.AddDays(-2).AddMinutes(-2)),
                (PaymentId: secondPaymentId, OrderId: secondOrderId, Token: secondToken,
                    CreatedAt: DateTimeOffset.UtcNow.AddDays(-2).AddMinutes(-1))
            })
            {
                db.Set<PaymentTransaction>().Add(PaymentTransaction.Create(item.PaymentId, item.OrderId,
                    PaymentChannelId.From(channelId), 100m, "IRR", item.Token, item.CreatedAt));
                var startedAttempt = PaymentStartAttempt.Create(item.PaymentId, item.OrderId, channelId, 100m,
                    "IRR", item.CreatedAt);
                startedAttempt.MarkStarted(item.Token, "https://gateway.invalid/payment");
                db.Set<PaymentStartAttempt>().Add(startedAttempt);
            }
            await db.SaveChangesAsync();
        }

        await using (var workerScope = factory.Services.CreateAsyncScope())
        {
            var services = workerScope.ServiceProvider;
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => PaymentVerificationWorker.VerifyPendingAsync(
                services, new PaymentsOptions { VerifyAfterMinutes = 1, AbandonAfterMinutes = 10 }, cancellation.Token));
        }

        await using var checkScope = factory.Services.CreateAsyncScope();
        var checkDb = checkScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var transaction = await checkDb.Set<PaymentTransaction>().AsNoTracking()
            .SingleAsync(item => item.Id == PaymentTransactionId.From(firstPaymentId));
        var attempt = await checkDb.Set<PaymentStartAttempt>().AsNoTracking().SingleAsync(item => item.Id == firstPaymentId);
        var untouched = await checkDb.Set<PaymentTransaction>().AsNoTracking()
            .SingleAsync(item => item.Id == PaymentTransactionId.From(secondPaymentId));
        var untouchedAttempt = await checkDb.Set<PaymentStartAttempt>().AsNoTracking()
            .SingleAsync(item => item.Id == secondPaymentId);
        Assert.True(cancellation.IsCancellationRequested);
        Assert.Equal(1, gateway.Calls);
        Assert.Equal(PaymentTransactionStatus.Failed, transaction.Status);
        Assert.Equal(PaymentStartAttemptStatus.Completed, attempt.Status);
        Assert.Equal(PaymentTransactionStatus.Pending, untouched.Status);
        Assert.Equal(PaymentStartAttemptStatus.Started, untouchedAttempt.Status);
    }

    private static async Task<Guid> CreatePendingPaymentAsync(TestApiFactory factory, Guid channelId)
    {
        var paymentId = Guid.NewGuid();
        var transaction = PaymentTransaction.Create(paymentId, Guid.NewGuid(), PaymentChannelId.From(channelId),
            100m, "IRR", $"retry-{paymentId:N}", DateTimeOffset.UtcNow.AddDays(-2));
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        db.Set<PaymentTransaction>().Add(transaction);
        await db.SaveChangesAsync();
        return paymentId;
    }

    private static async Task<Guid> PaymentOrderIdAsync(TestApiFactory factory, Guid paymentId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        return await db.Set<PaymentTransaction>().Where(transaction => transaction.Id == PaymentTransactionId.From(paymentId))
            .Select(transaction => transaction.OrderId).SingleAsync();
    }

    private static async Task InstallPaymentSuccessFailureTriggerAsync(TestApiFactory factory, string triggerName)
    {
        await using var connection = new SqlConnection(factory.InstanceConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            CREATE TRIGGER [Payments].[{triggerName}] ON [Payments].[PaymentTransactions]
            AFTER UPDATE AS
            BEGIN
                SET NOCOUNT ON;
                IF EXISTS (SELECT 1 FROM inserted currentRow INNER JOIN deleted oldRow
                    ON currentRow.[Id] = oldRow.[Id]
                    WHERE oldRow.[Status] = 1 AND currentRow.[Status] = 2)
                    THROW 51001, 'Simulated Payments result write failure.', 1;
            END
            """;
        await command.ExecuteNonQueryAsync();
    }

    private static async Task DropPaymentSuccessFailureTriggerAsync(TestApiFactory factory, string triggerName)
    {
        await using var connection = new SqlConnection(factory.InstanceConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"IF OBJECT_ID(N'[Payments].[{triggerName}]', N'TR') IS NOT NULL DROP TRIGGER [Payments].[{triggerName}]";
        await command.ExecuteNonQueryAsync();
    }

    private static async Task DropDatabaseAsync(string databaseName)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(databaseName, "^OnlineShopRetry_[0-9a-f]{32}$"))
            throw new InvalidOperationException("Refusing to drop a database outside this test's generated name.");
        var builder = new SqlConnectionStringBuilder(TestApiFactory.ConnectionString) { InitialCatalog = "master" };
        await using var connection = new SqlConnection(builder.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"IF DB_ID(N'{databaseName}') IS NOT NULL BEGIN ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{databaseName}]; END";
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<Session> LoginAsync(TestApiFactory factory, string email, bool backOffice,
        bool register = false)
    {
        using var client = factory.CreateClient();
        if (register)
        {
            using var registration = await client.PostAsJsonAsync("/api/auth/register",
                new { email, password = "Aa@123456", displayName = "OS-116 settlement customer" });
            Assert.Equal(System.Net.HttpStatusCode.Created, registration.StatusCode);
        }

        using var response = await client.PostAsJsonAsync(backOffice ? "/api/auth/login/backoffice" : "/api/auth/login",
            new { email, password = "Aa@123456" });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        var body = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        return new Session(factory.CreateClient(), body.GetProperty("accessToken").GetString());
    }

    private static async Task<PaymentTransaction> PaymentForTokenAsync(TestApiFactory factory, string token)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<PaymentsDbContext>()
            .Set<PaymentTransaction>().AsNoTracking().SingleAsync(item => item.Token == token);
    }


    private static async Task<int> RecordFromSeparateScopeAsync(TestApiFactory factory, PaymentTransaction candidate,
        DateTimeOffset failureAtUtc)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await PaymentVerificationWorker.RecordTransientFailureAsync(
            scope.ServiceProvider.GetRequiredService<PaymentsDbContext>(), candidate, failureAtUtc,
            CancellationToken.None);
    }

    private sealed class RetryPersistenceApiFactory(IPaymentGateway gateway,
        IOrderPaymentSettler? orderPaymentSettler = null, ILoggerProvider? loggerProvider = null,
        string? databaseName = null) : TestApiFactory(databaseName ?? $"OnlineShopRetry_{Guid.NewGuid():N}")
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IPaymentGateway>();
                services.AddSingleton<IPaymentGateway>(gateway);
                if (orderPaymentSettler is not null)
                {
                    services.RemoveAll<IOrderPaymentSettler>();
                    services.AddSingleton(orderPaymentSettler);
                }
                if (loggerProvider is not null)
                {
                    services.RemoveAll<ILoggerFactory>();
                    services.AddSingleton<ILoggerFactory>(new CapturingLoggerFactory(loggerProvider));
                }
            });
        }
    }

    private sealed class CommittingOrderPaymentSettler : IOrderPaymentSettler
    {
        public ConcurrentBag<Guid> CommittedPaymentIds { get; } = new();

        public Task<OrderPaymentSettlementResult> MarkPaidAsync(Guid orderId, Guid paymentTransactionId,
            decimal amount, string currency, string reference, CancellationToken cancellationToken = default)
        {
            CommittedPaymentIds.Add(paymentTransactionId);
            return Task.FromResult(OrderPaymentSettlementResult.SettledByThisPayment);
        }
    }

    private sealed class SuccessfulVerificationGateway : IPaymentGateway
    {
        public string Name => "Settlement gap test gateway";
        public PaymentRedirect Start(decimal amount, string currency) => throw new NotSupportedException();
        public bool IsSuccessfulCallback(string? status) => true;
        public bool VerifySignature(string token, string? signature) => true;
        public Task<GatewayVerification> VerifyAsync(string token, decimal amount,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new GatewayVerification(true, "test-reference", null));
        public Task<GatewayRefund> RefundAsync(string token, decimal amount,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed record CapturedLog(LogLevel Level, string Message,
        IReadOnlyDictionary<string, object?> Properties);

    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        private readonly ConcurrentQueue<CapturedLog> _entries = new();
        public IReadOnlyList<CapturedLog> Entries => _entries.ToArray();
        public ILogger CreateLogger(string categoryName) => new CapturingLogger(_entries);
        public void Dispose() { }
    }

    private sealed class CapturingLoggerFactory(ILoggerProvider loggerProvider) : ILoggerFactory
    {
        public ILogger CreateLogger(string categoryName) => loggerProvider.CreateLogger(categoryName);
        public void AddProvider(ILoggerProvider provider) { }
        public void Dispose() { }
    }

    private sealed class CapturingLogger(ConcurrentQueue<CapturedLog> entries) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var properties = state is IEnumerable<KeyValuePair<string, object?>> values
                ? values.ToDictionary(pair => pair.Key, pair => pair.Value)
                : new Dictionary<string, object?>();
            entries.Enqueue(new CapturedLog(logLevel, formatter(state, exception), properties));
        }
    }

    private sealed class SettlementRefundApiFactory() : TestApiFactory($"OnlineShopSettlementRefund_{Guid.NewGuid():N}")
    {
        protected override void Dispose(bool disposing)
        {
            try
            {
                base.Dispose(disposing);
            }
            finally
            {
                if (disposing)
                {
                    var options = new DbContextOptionsBuilder<PaymentsDbContext>()
                        .UseSqlServer(InstanceConnectionString)
                        .Options;
                    using var cleanup = new PaymentsDbContext(options);
                    cleanup.Database.EnsureDeleted();
                }
            }
        }
    }


    private sealed class CancelAfterKnownVerificationGateway(CancellationTokenSource cancellation) : IPaymentGateway
    {
        private int _calls;
        public int Calls => Volatile.Read(ref _calls);
        public string Name => "Cancellation result test gateway";
        public PaymentRedirect Start(decimal amount, string currency) => throw new NotSupportedException();
        public bool IsSuccessfulCallback(string? status) => false;
        public bool VerifySignature(string token, string? signature) => false;
        public Task<GatewayVerification> VerifyAsync(string token, decimal amount,
            CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _calls);
            cancellation.Cancel();
            return Task.FromResult(new GatewayVerification(false, null, "declined"));
        }
        public Task<GatewayRefund> RefundAsync(string token, decimal amount,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class TransientVerificationGateway : IPaymentGateway
    {
        private readonly ConcurrentQueue<DateTimeOffset> _callFinishedAtUtc = new();
        public IReadOnlyList<DateTimeOffset> CallFinishedAtUtc => _callFinishedAtUtc.ToArray();
        public string Name => "Transient verification test gateway";
        public PaymentRedirect Start(decimal amount, string currency) => throw new NotSupportedException();
        public bool IsSuccessfulCallback(string? status) => false;
        public bool VerifySignature(string token, string? signature) => false;
        public Task<GatewayVerification> VerifyAsync(string token, decimal amount,
            CancellationToken cancellationToken = default)
        {
            _callFinishedAtUtc.Enqueue(DateTimeOffset.UtcNow);
            throw new PaymentGatewayUnavailableException("Simulated transient verification failure.");
        }
        public Task<GatewayRefund> RefundAsync(string token, decimal amount,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}