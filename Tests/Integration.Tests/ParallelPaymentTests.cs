using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OnlineShop.Services.Loyalty.Domain.Wallets;
using OnlineShop.Services.Loyalty.Domain.Wallets.Enumerations;
using OnlineShop.Services.Loyalty.Domain.LoyaltyClub;
using OnlineShop.Services.Loyalty.Domain.LoyaltyClub.Enumerations;
using OnlineShop.Services.Loyalty.Persistence;
using OnlineShop.Services.Inventory.Persistence;
using OnlineShop.Services.Payments.Domain.Refunds;
using OnlineShop.Services.Payments.Domain.Refunds.Enumerations;
using OnlineShop.Services.Payments.Domain.Refunds.StronglyTypeds;
using OnlineShop.Services.Payments.Domain.Transactions;
using OnlineShop.Services.Payments.Domain.Transactions.Enumerations;
using OnlineShop.Services.Payments.Domain.Transactions.StronglyTypeds;
using OnlineShop.Services.Payments.Domain.Channels.StronglyTypeds;
using OnlineShop.Services.Payments;
using OnlineShop.Services.Payments.Features.Verification;
using OnlineShop.Services.Payments.Features.Refunds;
using OnlineShop.Services.Payments.Infrastructure;
using OnlineShop.Services.Payments.Persistence;
using OnlineShop.Services.Returns.Domain.ReturnRequests;
using OnlineShop.Services.Returns.Persistence;
using OnlineShop.Integration.Tests.Infrastructure;
using OnlineShop.Shared.Contracts;
using Xunit;

namespace OnlineShop.Integration.Tests;

/// <summary>
/// §13.5: the money paths. A gateway retries its callback, a buyer double-clicks, and the same
/// refund is requested from several tabs — none of those may create a second payment or refund more
/// than was paid (D-08, D-15).
/// </summary>
[Collection(IntegrationCollection.Name)]
public sealed class ParallelPaymentTests
{
    private readonly ApiFixture _fixture;

    public ParallelPaymentTests(ApiFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Sep_channel_is_visible_to_backoffice_but_not_checkout_and_cannot_start_the_simulator()
    {
        var (_, customer, orderId, _) = await PendingBasketAsync(quantity: 1);
        var name = $"SEP {Guid.NewGuid():N}"[..20];
        using var created = await _fixture.BackOffice.PostJsonAsync("/api/payments/channels", new
        {
            name,
            kind = 1,
            provider = "sep",
            terminalName = (string?)null,
            accountingAccountId = Guid.NewGuid()
        });
        await created.ExpectAsync(HttpStatusCode.Created, "create a disabled SEP channel");
        var sepId = (await created.JsonAsync()).GetProperty("id").GetGuid();

        using var adminList = await _fixture.BackOffice.GetAsync("/api/payments/channels");
        await adminList.ExpectAsync(HttpStatusCode.OK, "list payment channels in BackOffice");
        var sep = (await adminList.JsonAsync()).EnumerateArray()
            .Single(channel => channel.GetProperty("id").GetGuid() == sepId);
        Assert.False(sep.GetProperty("isActive").GetBoolean());

        using var checkoutList = await _fixture.Anonymous.GetAsync("/api/payments/channels/active");
        await checkoutList.ExpectAsync(HttpStatusCode.OK, "list channels offered to checkout");
        Assert.DoesNotContain((await checkoutList.JsonAsync()).EnumerateArray(),
            channel => channel.GetProperty("id").GetGuid() == sepId);

        var gatewayStarts = _fixture.Factory.GatewayStartCalls;
        using var start = await customer.PostJsonAsync("/api/payments/checkout",
            new { orderId, channelId = sepId });
        await start.ExpectAsync(HttpStatusCode.Conflict, "refuse to start an unverified SEP channel");
        Assert.Equal("payment.channel_not_ready", await start.ProblemCodeAsync());
        Assert.Equal(gatewayStarts, _fixture.Factory.GatewayStartCalls);
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentStartAttempts] WHERE [OrderId] = @order", ("@order", orderId)));
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order", ("@order", orderId)));
    }

    [Fact]
    public async Task An_unsupported_stored_order_currency_is_rejected_before_a_payment_transaction_is_created()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        Assert.Equal(1, await Sql.StatementAsync(
            "UPDATE [Orders].[Orders] SET [Currency] = N'XYZ' WHERE [Id] = @order", ("@order", orderId)));
        var gatewayStarts = _fixture.Factory.GatewayStartCalls;

        using var response = await customer.PostJsonAsync("/api/payments/checkout", new { orderId, channelId = channel });

        await response.ExpectAsync(HttpStatusCode.Conflict, "reject an unsupported persisted currency");
        Assert.Equal("payment.currency_unsupported", await response.ProblemCodeAsync());
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order", ("@order", orderId)));
        Assert.Equal(gatewayStarts, _fixture.Factory.GatewayStartCalls);
    }

    [Fact]
    public async Task An_unsupported_stored_order_currency_cannot_be_settled_by_an_irr_transaction()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        var (token, signature) = await TestData.StartPaymentAsync(customer, orderId, channel);
        Assert.Equal(1, await Sql.StatementAsync(
            "UPDATE [Orders].[Orders] SET [Currency] = N'XYZ' WHERE [Id] = @order", ("@order", orderId)));
        await SetPaymentMoneyAsync(token, 123_450m, "IRR");

        using var response = await TestData.ConfirmPaymentAsync(customer, token, signature);

        await response.ExpectAsync(HttpStatusCode.Conflict, "reject settlement against an unsupported order currency");
        Assert.Equal(2m, await Sql.ScalarAsync(
            "SELECT [Status] FROM [Orders].[Orders] WHERE [Id] = @order", ("@order", orderId)));
        Assert.Equal((int)PaymentTransactionStatus.Pending, await Sql.ScalarAsync(
            "SELECT [Status] FROM [Payments].[PaymentTransactions] WHERE [Token] = @token", ("@token", token)));
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Accounting].[Invoices] WHERE [OrderId] = @order", ("@order", orderId)));
    }

    [Theory]
    [InlineData("Walelt")]
    [InlineData("999")]
    public async Task An_explicit_unknown_refund_destination_is_rejected_without_financial_calls(string destination)
    {
        var (_, _, orderId, _) = await PaidBasketAsync(quantity: 1);
        var refundCountBefore = await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[Refunds] WHERE [OrderId] = @order", ("@order", orderId));
        var walletCallsBefore = _fixture.Factory.WalletRefundCreditCalls;
        var gatewayCallsBefore = _fixture.Factory.GatewayRefundCalls;

        using var response = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "IRR", amount = 1m, destination, reason = "invalid destination probe" },
            $"invalid-destination-{Guid.NewGuid():N}");

        await response.ExpectAsync(HttpStatusCode.BadRequest, "reject an explicitly invalid refund destination");
        Assert.Equal(refundCountBefore, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[Refunds] WHERE [OrderId] = @order", ("@order", orderId)));
        Assert.Equal(walletCallsBefore, _fixture.Factory.WalletRefundCreditCalls);
        Assert.Equal(gatewayCallsBefore, _fixture.Factory.GatewayRefundCalls);
    }

    [Theory]
    [InlineData("wAlLeT", "Wallet")]
    [InlineData("gAtEwAy", "Gateway")]
    public async Task Valid_refund_destination_names_remain_case_insensitive(string destination,
        string expectedDestination)
    {
        var (_, _, orderId, _) = await PaidBasketAsync(quantity: 1);
        var walletCallsBefore = _fixture.Factory.WalletRefundCreditCalls;
        var gatewayCallsBefore = _fixture.Factory.GatewayRefundCalls;

        using var response = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "IRR", amount = 1m, destination, reason = "case-insensitive destination" },
            $"valid-destination-{Guid.NewGuid():N}");

        await response.ExpectAsync(HttpStatusCode.OK, "preserve valid destination names without case sensitivity");
        Assert.Equal(expectedDestination, (await response.JsonAsync()).GetProperty("destination").GetString());
        Assert.Equal(walletCallsBefore + (expectedDestination == "Wallet" ? 1 : 0),
            _fixture.Factory.WalletRefundCreditCalls);
        Assert.Equal(gatewayCallsBefore + (expectedDestination == "Gateway" ? 1 : 0),
            _fixture.Factory.GatewayRefundCalls);
    }

    [Fact]
    public async Task Wallet_evidence_writer_rejects_an_existing_transaction_before_tracking_or_mutation()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var customerId = await CustomerIdAsync(customer);
        var currency = await CurrencyForLatestPaidPaymentAsync(orderId);
        await SetWalletCurrencyAsync(customerId, currency);
        var amount = 1m;
        var key = $"wallet-evidence-open-transaction-{Guid.NewGuid():N}";
        var refundId = await SeedRequestedRefundAsync(orderId, amount, currency, key, customerId);

        await using (var creditScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var wallet = creditScope.ServiceProvider.GetRequiredService<IPaymentRefundWallet>();
            await wallet.CreditAsync(refundId, customerId, amount, currency, "matching test evidence",
                $"refund:{key}", $"refund:{key}");
        }

        await using (var evidenceScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var db = evidenceScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var refund = await db.Set<Refund>().AsNoTracking().SingleAsync(item =>
                item.Id == OnlineShop.Services.Payments.Domain.Refunds.StronglyTypeds.RefundId.From(refundId));
            var wallet = evidenceScope.ServiceProvider.GetRequiredService<IPaymentRefundWallet>();
            var evidence = await wallet.FindAsync(refundId);
            Assert.True(RefundResultWriter.IsExactCompletionEvidence(refund, evidence));
        }

        RefundStatus beforeStatus;
        string? beforeReference;
        DateTimeOffset? beforeCompletedAt;
        await using (var beforeScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var db = beforeScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var refund = await db.Set<Refund>().AsNoTracking().SingleAsync(item =>
                item.Id == OnlineShop.Services.Payments.Domain.Refunds.StronglyTypeds.RefundId.From(refundId));
            beforeStatus = refund.Status;
            beforeReference = refund.Reference;
            beforeCompletedAt = refund.CompletedAt;
        }
        Assert.Equal(RefundStatus.Requested, beforeStatus);
        Assert.Null(beforeReference);
        Assert.Null(beforeCompletedAt);

        await using (var writerScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var db = writerScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            await using var transaction = await db.Database.BeginTransactionAsync();
            var writer = writerScope.ServiceProvider.GetRequiredService<IRefundResultWriter>();
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                writer.RecordWalletEvidenceAsync(refundId, DateTimeOffset.UtcNow));

            // A caller may save later work in this scope; rejected evidence must not leave a tracked mutation behind.
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        await using var afterScope = _fixture.Factory.Services.CreateAsyncScope();
        var verify = afterScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var persisted = await verify.Set<Refund>().AsNoTracking().SingleAsync(item =>
            item.Id == OnlineShop.Services.Payments.Domain.Refunds.StronglyTypeds.RefundId.From(refundId));
        Assert.Equal(beforeStatus, persisted.Status);
        Assert.Equal(beforeReference, persisted.Reference);
        Assert.Equal(beforeCompletedAt, persisted.CompletedAt);
    }

    [Theory]
    [InlineData("TOM", 12_345, 123_450)]
    [InlineData("IRR", 123_450, 123_450)]
    public async Task Checkout_sends_and_persists_one_exact_rial_pair_then_the_callback_settles(
        string orderCurrency, decimal orderAmount, decimal expectedRialAmount)
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        await SetPendingOrderMoneyAsync(orderId, orderAmount, orderCurrency);
        var gatewayStarts = _fixture.Factory.GatewayStartCalls;

        var (token, signature) = await TestData.StartPaymentAsync(customer, orderId, channel);

        Assert.Equal(gatewayStarts + 1, _fixture.Factory.GatewayStartCalls);
        Assert.Equal(new PaymentStartCall(expectedRialAmount, "IRR"), _fixture.Factory.LastGatewayStart);
        await using (var independentScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var db = independentScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var payment = await db.Set<PaymentTransaction>().AsNoTracking().SingleAsync(item => item.Token == token);
            Assert.Equal(expectedRialAmount, payment.Amount);
            Assert.Equal("IRR", payment.Currency);
        }

        await (await TestData.ConfirmPaymentAsync(customer, token, signature))
            .ExpectAsync(HttpStatusCode.OK, "settle the order with the exact persisted IRR transaction");
        Assert.Equal(7m, await Sql.ScalarAsync(
            "SELECT [Status] FROM [Orders].[Orders] WHERE [Id] = @order", ("@order", orderId)));
    }

    [Fact]
    public async Task A_lost_gateway_start_response_leaves_the_attempt_blocking_retries()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        var gatewayCallsBefore = _fixture.Factory.GatewayStartCalls;
        var acceptedBefore = _fixture.Factory.AcceptedGatewayStarts.Count;
        _fixture.Factory.LoseNextGatewayStartResponse();

        using var firstResponse = await customer.PostJsonAsync("/api/payments/checkout",
            new { orderId, channelId = channel });
        await firstResponse.ExpectAsync(HttpStatusCode.Conflict,
            "the gateway accepted the first start, but its response was lost");
        Assert.Equal("payment.start_under_review", await firstResponse.ProblemCodeAsync());
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order", ("@order", orderId)));

        using var secondResponse = await customer.PostJsonAsync("/api/payments/checkout",
            new { orderId, channelId = channel });
        await secondResponse.ExpectAsync(HttpStatusCode.Conflict, "refuse a new start while the previous result is unknown");
        Assert.Equal("payment.start_under_review", await secondResponse.ProblemCodeAsync());

        Assert.Equal(gatewayCallsBefore + 1, _fixture.Factory.GatewayStartCalls);
        var accepted = _fixture.Factory.AcceptedGatewayStarts.Skip(acceptedBefore).ToArray();
        Assert.Single(accepted);
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order", ("@order", orderId)));
        await using var independentScope = _fixture.Factory.Services.CreateAsyncScope();
        var payments = independentScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var attempt = await payments.Set<PaymentStartAttempt>().AsNoTracking().SingleAsync(item => item.OrderId == orderId);
        Assert.Equal(PaymentStartAttemptStatus.OutcomeUnknown, attempt.Status);
        Assert.Equal(channel, attempt.ChannelId);
        Assert.Null(attempt.GatewayToken);
    }

    [Fact]
    public async Task A_gateway_response_followed_by_result_write_failure_keeps_the_attempt_blocking()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        var trigger = $"RejectStartResult_{Guid.NewGuid():N}";
        var gatewayCallsBefore = _fixture.Factory.GatewayStartCalls;
        var acceptedBefore = _fixture.Factory.AcceptedGatewayStarts.Count;
        await Sql.StatementAsync($"""
            CREATE TRIGGER [Payments].[{trigger}]
            ON [Payments].[PaymentStartAttempts]
            AFTER UPDATE
            AS
            BEGIN
                IF EXISTS (SELECT 1 FROM inserted WHERE [OrderId] = '{orderId:D}' AND [Status] = 3)
                BEGIN
                    ;THROW 51094, 'Simulated local payment start-result persistence failure.', 1;
                END
            END
            """);

        try
        {
            using var firstResponse = await customer.PostJsonAsync("/api/payments/checkout",
                new { orderId, channelId = channel });
            await firstResponse.ExpectAsync(HttpStatusCode.Conflict,
                "the gateway response arrived, but SQL rejected the result update");
            Assert.Equal("payment.start_under_review", await firstResponse.ProblemCodeAsync());
        }
        finally
        {
            await Sql.StatementAsync($"DROP TRIGGER [Payments].[{trigger}]");
        }

        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order", ("@order", orderId)));
        using var secondResponse = await customer.PostJsonAsync("/api/payments/checkout",
            new { orderId, channelId = channel });
        await secondResponse.ExpectAsync(HttpStatusCode.Conflict, "block a second start after result persistence failed");
        Assert.Equal("payment.start_under_review", await secondResponse.ProblemCodeAsync());

        Assert.Equal(gatewayCallsBefore + 1, _fixture.Factory.GatewayStartCalls);
        var accepted = _fixture.Factory.AcceptedGatewayStarts.Skip(acceptedBefore).ToArray();
        Assert.Single(accepted);
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order", ("@order", orderId)));
        await using var independentScope = _fixture.Factory.Services.CreateAsyncScope();
        var payments = independentScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var attempt = await payments.Set<PaymentStartAttempt>().AsNoTracking().SingleAsync(item => item.OrderId == orderId);
        Assert.Equal(PaymentStartAttemptStatus.OutcomeUnknown, attempt.Status);
        Assert.Equal(channel, attempt.ChannelId);
        Assert.Null(attempt.GatewayToken);
    }

    [Fact]
    public async Task A_failed_initial_attempt_insert_never_calls_the_gateway()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        var trigger = $"RejectStartClaim_{Guid.NewGuid():N}";
        var gatewayCallsBefore = _fixture.Factory.GatewayStartCalls;
        var acceptedBefore = _fixture.Factory.AcceptedGatewayStarts.Count;
        await Sql.StatementAsync($"""
            CREATE TRIGGER [Payments].[{trigger}]
            ON [Payments].[PaymentStartAttempts]
            INSTEAD OF INSERT
            AS
            BEGIN
                ;THROW 51095, 'Simulated initial attempt registration failure.', 1;
            END
            """);

        try
        {
            using var response = await customer.PostJsonAsync("/api/payments/checkout",
                new { orderId, channelId = channel });
            Assert.False(response.IsSuccessStatusCode);
        }
        finally
        {
            await Sql.StatementAsync($"DROP TRIGGER [Payments].[{trigger}]");
        }

        Assert.Equal(gatewayCallsBefore, _fixture.Factory.GatewayStartCalls);
        Assert.Equal(acceptedBefore, _fixture.Factory.AcceptedGatewayStarts.Count);
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentStartAttempts] WHERE [OrderId] = @order", ("@order", orderId)));
    }

    [Fact]
    public async Task A_lost_browser_response_replays_the_stored_start_without_a_second_gateway_call()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        var gatewayCallsBefore = _fixture.Factory.GatewayStartCalls;
        var acceptedBefore = _fixture.Factory.AcceptedGatewayStarts.Count;
        using var browserClient = new HttpClient(new DropFirstStartPaymentResponseHandler(
            _fixture.Factory.Server.CreateHandler()))
        {
            BaseAddress = new Uri("http://localhost")
        };
        browserClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customer.AccessToken);

        await Assert.ThrowsAsync<HttpRequestException>(() => browserClient.PostAsJsonAsync(
            "/api/payments/checkout", new { orderId, channelId = channel }));

        await using (var independentScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var payments = independentScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var attempt = await payments.Set<PaymentStartAttempt>().AsNoTracking().SingleAsync(item => item.OrderId == orderId);
            Assert.Equal(PaymentStartAttemptStatus.Started, attempt.Status);
            Assert.NotNull(attempt.GatewayToken);
            Assert.NotNull(attempt.RedirectUrl);
            var transaction = await payments.Set<PaymentTransaction>().AsNoTracking()
                .SingleAsync(item => item.Id == PaymentTransactionId.From(attempt.Id));
            Assert.Equal(attempt.GatewayToken, transaction.Token);
        }

        using var retry = await customer.PostJsonAsync("/api/payments/checkout", new { orderId, channelId = channel });
        await retry.ExpectAsync(HttpStatusCode.OK, "replay the stored redirect after the browser lost its response");
        var replay = await retry.JsonAsync();

        Assert.Equal(gatewayCallsBefore + 1, _fixture.Factory.GatewayStartCalls);
        var accepted = _fixture.Factory.AcceptedGatewayStarts.Skip(acceptedBefore).ToArray();
        Assert.Single(accepted);
        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order", ("@order", orderId)));
        await using var replayScope = _fixture.Factory.Services.CreateAsyncScope();
        var replayDb = replayScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var storedAttempt = await replayDb.Set<PaymentStartAttempt>().AsNoTracking().SingleAsync(item => item.OrderId == orderId);
        Assert.Equal(storedAttempt.Id, replay.GetProperty("paymentId").GetGuid());
        Assert.Equal(storedAttempt.RedirectUrl, replay.GetProperty("redirectUrl").GetString());
    }

    [Fact]
    public async Task Concurrent_start_and_channel_change_cannot_replace_an_unknown_attempt_or_call_gateway_twice()
    {
        var (_, customer, orderId, firstChannel) = await PendingBasketAsync(quantity: 1);
        var secondChannel = await TestData.CreatePaymentChannelAsync(_fixture.BackOffice);
        var entered = _fixture.Factory.BlockNextGatewayStart();
        _fixture.Factory.LoseNextGatewayStartResponse();
        var gatewayCallsBefore = _fixture.Factory.GatewayStartCalls;
        var acceptedBefore = _fixture.Factory.AcceptedGatewayStarts.Count;
        var firstIdempotencyKey = $"start-first-{Guid.NewGuid():N}";
        var competingIdempotencyKey = $"start-competing-{Guid.NewGuid():N}";
        Assert.NotEqual(firstIdempotencyKey, competingIdempotencyKey);
        var firstTask = StartPaymentWithKeyAsync(customer, orderId, firstChannel, firstIdempotencyKey);

        try
        {
            await entered.WaitAsync(TimeSpan.FromSeconds(30));
            await using (var claimScope = _fixture.Factory.Services.CreateAsyncScope())
            {
                var claimDb = claimScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
                var claimedAttempt = await claimDb.Set<PaymentStartAttempt>().AsNoTracking()
                    .SingleAsync(item => item.OrderId == orderId);
                Assert.Equal(PaymentStartAttemptStatus.OutcomeUnknown, claimedAttempt.Status);
            }

            using var competing = await StartPaymentWithKeyAsync(customer, orderId, secondChannel,
                competingIdempotencyKey);
            await competing.ExpectAsync(HttpStatusCode.Conflict, "reject a different channel while the start is in progress");
            Assert.Equal("PAYMENT_IN_PROGRESS", await competing.ProblemCodeAsync());
        }
        finally
        {
            _fixture.Factory.ReleaseBlockedGatewayStart();
        }

        using var firstResponse = await firstTask;
        await firstResponse.ExpectAsync(HttpStatusCode.Conflict, "keep the first accepted start under review");
        Assert.Equal("payment.start_under_review", await firstResponse.ProblemCodeAsync());
        using var changedRetry = await customer.PostJsonAsync("/api/payments/checkout",
            new { orderId, channelId = secondChannel });
        await changedRetry.ExpectAsync(HttpStatusCode.Conflict, "keep a channel-mismatched unknown attempt blocked");
        Assert.Equal("payment.start_attempt_conflict", await changedRetry.ProblemCodeAsync());

        Assert.Equal(gatewayCallsBefore + 1, _fixture.Factory.GatewayStartCalls);
        Assert.Single(_fixture.Factory.AcceptedGatewayStarts.Skip(acceptedBefore));
        await using var independentScope = _fixture.Factory.Services.CreateAsyncScope();
        var payments = independentScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var attempt = await payments.Set<PaymentStartAttempt>().AsNoTracking().SingleAsync(item => item.OrderId == orderId);
        Assert.Equal(firstChannel, attempt.ChannelId);
        Assert.Equal(PaymentStartAttemptStatus.OutcomeUnknown, attempt.Status);
        Assert.Equal(0L, await payments.Set<PaymentTransaction>().AsNoTracking()
            .LongCountAsync(item => item.OrderId == orderId));
    }

    [Fact]
    public async Task A_different_idempotency_key_cannot_replay_an_active_start_attempt()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        var entered = _fixture.Factory.BlockNextGatewayStart();
        var gatewayCallsBefore = _fixture.Factory.GatewayStartCalls;
        var firstKey = $"start-k1-{Guid.NewGuid():N}";
        var secondKey = $"start-k2-{Guid.NewGuid():N}";
        var firstTask = StartPaymentWithKeyAsync(customer, orderId, channel, firstKey);

        try
        {
            await entered.WaitAsync(TimeSpan.FromSeconds(30));
            using var secondResponse = await StartPaymentWithKeyAsync(customer, orderId, channel, secondKey);
            await secondResponse.ExpectAsync(HttpStatusCode.Conflict,
                "reject a second payment intent while the first key is in progress");
            Assert.Equal("PAYMENT_IN_PROGRESS", await secondResponse.ProblemCodeAsync());
            Assert.Equal(gatewayCallsBefore + 1, _fixture.Factory.GatewayStartCalls);
        }
        finally
        {
            _fixture.Factory.ReleaseBlockedGatewayStart();
        }

        using var firstResponse = await firstTask;
        await firstResponse.ExpectAsync(HttpStatusCode.OK, "finish the first payment intent");
        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentStartAttempts] WHERE [OrderId] = @order",
            ("@order", orderId)));
        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order",
            ("@order", orderId)));
    }

    [Fact]
    public async Task A_same_key_with_a_different_payment_intent_conflicts_without_aliasing_the_active_attempt()
    {
        var (_, customer, orderId, firstChannel) = await PendingBasketAsync(quantity: 1);
        var secondChannel = await TestData.CreatePaymentChannelAsync(_fixture.BackOffice);
        var entered = _fixture.Factory.BlockNextGatewayStart();
        var key = $"same-key-mismatch-{Guid.NewGuid():N}";
        var gatewayCallsBefore = _fixture.Factory.GatewayStartCalls;
        var firstTask = StartPaymentWithKeyAsync(customer, orderId, firstChannel, key);

        try
        {
            await entered.WaitAsync(TimeSpan.FromSeconds(30));
            using var mismatch = await StartPaymentWithKeyAsync(customer, orderId, secondChannel, key);
            await mismatch.ExpectAsync(HttpStatusCode.Conflict, "reject reuse of a key for a different channel");
            Assert.Equal("payment.start_attempt_conflict", await mismatch.ProblemCodeAsync());
            Assert.Equal(gatewayCallsBefore + 1, _fixture.Factory.GatewayStartCalls);
        }
        finally
        {
            _fixture.Factory.ReleaseBlockedGatewayStart();
        }

        using var first = await firstTask;
        await first.ExpectAsync(HttpStatusCode.OK, "finish the original intent");
        Assert.Equal(gatewayCallsBefore + 1, _fixture.Factory.GatewayStartCalls);
    }

    [Fact]
    public async Task An_invalid_idempotency_key_is_rejected_before_claiming_the_order()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        var gatewayCallsBefore = _fixture.Factory.GatewayStartCalls;
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/payments/checkout")
        {
            Content = JsonContent.Create(new { orderId, channelId = channel },
                options: new JsonSerializerOptions(JsonSerializerDefaults.Web))
        };
        request.Headers.TryAddWithoutValidation("Idempotency-Key", new string('k', 129));

        using var response = await customer.Client.SendAsync(request);

        await response.ExpectAsync(HttpStatusCode.BadRequest, "reject a key exceeding the documented limit");
        Assert.Equal("payment.idempotency_key_invalid", await response.ProblemCodeAsync());
        Assert.Equal(gatewayCallsBefore, _fixture.Factory.GatewayStartCalls);
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentStartAttempts] WHERE [OrderId] = @order",
            ("@order", orderId)));
    }

    [Fact]
    public async Task A_definitively_rejected_start_replays_the_same_key_without_calling_the_gateway_again()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        var key = $"start-rejected-{Guid.NewGuid():N}";
        var gatewayCallsBefore = _fixture.Factory.GatewayStartCalls;
        _fixture.Factory.RejectNextGatewayStart();

        using (var first = await StartPaymentWithKeyAsync(customer, orderId, channel, key))
        {
            await first.ExpectAsync(HttpStatusCode.Conflict, "record the gateway's definitive rejection");
            Assert.Equal("payment.gateway_start_rejected", await first.ProblemCodeAsync());
        }

        using var replay = await StartPaymentWithKeyAsync(customer, orderId, channel, key);
        await replay.ExpectAsync(HttpStatusCode.Conflict, "replay the stored definitive rejection");
        Assert.Equal("payment.gateway_start_rejected", await replay.ProblemCodeAsync());
        Assert.Equal(gatewayCallsBefore + 1, _fixture.Factory.GatewayStartCalls);
        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentStartAttempts] WHERE [OrderId] = @order",
            ("@order", orderId)));

        using var nextIntent = await StartPaymentWithKeyAsync(customer, orderId, channel, $"start-next-{Guid.NewGuid():N}");
        await nextIntent.ExpectAsync(HttpStatusCode.OK, "allow a fresh key after the rejected attempt has ended");
        Assert.Equal(gatewayCallsBefore + 2, _fixture.Factory.GatewayStartCalls);
        Assert.Equal(2L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentStartAttempts] WHERE [OrderId] = @order", ("@order", orderId)));
    }

    [Fact]
    public async Task A_lost_keyed_start_response_replays_the_same_payment_and_redirect()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        var key = $"start-lost-{Guid.NewGuid():N}";
        var gatewayCallsBefore = _fixture.Factory.GatewayStartCalls;
        using var browserClient = new HttpClient(new DropFirstStartPaymentResponseHandler(
            _fixture.Factory.Server.CreateHandler())) { BaseAddress = new Uri("http://localhost") };
        browserClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customer.AccessToken);

        using var firstRequest = new HttpRequestMessage(HttpMethod.Post, "/api/payments/checkout")
        {
            Content = JsonContent.Create(new { orderId, channelId = channel },
                options: new JsonSerializerOptions(JsonSerializerDefaults.Web))
        };
        firstRequest.Headers.TryAddWithoutValidation("Idempotency-Key", key);
        await Assert.ThrowsAsync<HttpRequestException>(() => browserClient.SendAsync(firstRequest));

        using var replay = await StartPaymentWithKeyAsync(customer, orderId, channel, key);
        await replay.ExpectAsync(HttpStatusCode.OK, "replay the keyed result after the browser lost its response");
        using var body = await replay.Content.ReadAsStreamAsync();
        using var json = await JsonDocument.ParseAsync(body);
        Assert.Equal("started", json.RootElement.GetProperty("status").GetString());
        Assert.NotNull(json.RootElement.GetProperty("redirectUrl").GetString());
        Assert.Equal(gatewayCallsBefore + 1, _fixture.Factory.GatewayStartCalls);
        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentStartAttempts] WHERE [OrderId] = @order AND [IdempotencyKey] = @key",
            ("@order", orderId), ("@key", key)));
    }

    [Fact]
    public async Task A_completed_keyed_payment_replays_its_final_status_without_a_redirect()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        var key = $"start-completed-{Guid.NewGuid():N}";
        using var started = await StartPaymentWithKeyAsync(customer, orderId, channel, key);
        await started.ExpectAsync(HttpStatusCode.OK, "start a keyed payment");
        var startedJson = await started.JsonAsync();
        var paymentId = startedJson.GetProperty("paymentId").GetGuid();
        var redirect = new Uri(startedJson.GetProperty("redirectUrl").GetString()!);
        var query = System.Web.HttpUtility.ParseQueryString(redirect.Query);
        using var callback = await TestData.ConfirmPaymentAsync(customer, query["token"]!, query["sig"]!);
        await callback.ExpectAsync(HttpStatusCode.OK, "settle the keyed payment callback");
        Assert.Equal(paymentId, (await callback.JsonAsync()).GetProperty("paymentId").GetGuid());

        using var replay = await StartPaymentWithKeyAsync(customer, orderId, channel, key);
        await replay.ExpectAsync(HttpStatusCode.OK, "return the completed payment result for its key");
        var result = await replay.JsonAsync();
        Assert.Equal(paymentId, result.GetProperty("paymentId").GetGuid());
        Assert.Equal("paid", result.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, result.GetProperty("redirectUrl").ValueKind);
        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order",
            ("@order", orderId)));
    }

    [Fact]
    public async Task A_toman_amount_outside_payment_storage_capacity_is_rejected_before_gateway_start()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        await SetPendingOrderMoneyAsync(orderId, 1_000_000_000_000_000m, "TOM");
        var gatewayStarts = _fixture.Factory.GatewayStartCalls;

        using var response = await customer.PostJsonAsync("/api/payments/checkout", new { orderId, channelId = channel });

        await response.ExpectAsync(HttpStatusCode.Conflict, "reject a converted amount outside decimal(18,2)");
        Assert.Equal("payment.amount_out_of_range", await response.ProblemCodeAsync());
        Assert.Equal(gatewayStarts, _fixture.Factory.GatewayStartCalls);
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order", ("@order", orderId)));
    }

    [Fact]
    public async Task Mixed_successful_payment_currencies_block_a_new_refund_without_financial_effects()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        var first = await TestData.StartPaymentAsync(customer, orderId, channel);
        var second = await CreateAdditionalAcceptedPaymentAsync(orderId, channel, first.Token);
        await (await TestData.ConfirmPaymentAsync(customer, first.Token, first.Signature))
            .ExpectAsync(HttpStatusCode.OK, "settle the first payment for mixed-currency fixture");
        Assert.Equal(1, await Sql.StatementAsync(
            "UPDATE [Payments].[PaymentTransactions] SET [Currency] = N'IRR' WHERE [Token] = @token",
            ("@token", first.Token)));
        Assert.Equal(1, await Sql.StatementAsync(
            "UPDATE [Payments].[PaymentTransactions] SET [Status] = 2, [Currency] = N'TOM', [SettledAt] = SYSUTCDATETIME() WHERE [Token] = @token",
            ("@token", second.Token)));

        var response = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "IRR", amount = 1m, destination = "Wallet", reason = "mixed currency guard" },
            $"mixed-payment-currency-{Guid.NewGuid():N}");

        await response.ExpectAsync(HttpStatusCode.BadRequest, "reject a cap that combines different payment currencies");
        Assert.Equal("payment.refund_currency_unverifiable", await response.ProblemCodeAsync());
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[Refunds] WHERE [OrderId] = @order", ("@order", orderId)));
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Loyalty].[WalletTransactions] wallet INNER JOIN [Orders].[Orders] orders ON orders.[CustomerId] = wallet.[UserId] WHERE orders.[Id] = @order AND wallet.[Kind] = 1",
            ("@order", orderId)));
    }

    [Fact]
    public async Task A_mixed_currency_reserved_refund_blocks_new_money_but_registered_replay_stays_read_only()
    {
        var (_, _, orderId, _) = await PaidBasketAsync(quantity: 1);
        var key = $"mixed-reserved-refund-{Guid.NewGuid():N}";
        var sourceCurrency = await CurrencyForLatestPaidPaymentAsync(orderId);
        var mismatchedCurrency = sourceCurrency == "TOM" ? "IRR" : "TOM";
        var refundId = await SeedRequestedRefundAsync(orderId, 10m, mismatchedCurrency, key);

        using var replay = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, amount = 10m, destination = "Wallet", reason = "read-only replay" }, key);
        await replay.ExpectAsync(HttpStatusCode.OK, "replay the already registered refund before checking mixed history");
        var replayBody = await replay.JsonAsync();
        Assert.Equal(refundId, replayBody.GetProperty("id").GetGuid());
        Assert.Equal("Requested", replayBody.GetProperty("status").GetString());

        using var fresh = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "IRR", amount = 1m, destination = "Wallet", reason = "new request with mixed history" },
            $"mixed-reserved-new-{Guid.NewGuid():N}");
        await fresh.ExpectAsync(HttpStatusCode.BadRequest, "block a new request when an effective refund has another currency");
        Assert.Equal("payment.refund_currency_unverifiable", await fresh.ProblemCodeAsync());
        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[Refunds] WHERE [OrderId] = @order", ("@order", orderId)));
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Loyalty].[WalletTransactions] WHERE [IdempotencyKey] = @key",
            ("@key", $"refund:{key}")));
    }

    [Theory]
    [InlineData("IRR", 20_000)]
    [InlineData("TOM", 2_000)]
    public async Task Wallet_refund_credits_the_actual_wallet_currency_without_changing_the_payments_amount(
        string walletCurrency, decimal expectedWalletCredit)
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        Assert.Equal(1, await Sql.StatementAsync(
            "UPDATE [Payments].[PaymentTransactions] SET [Amount] = 123450, [Currency] = N'IRR' WHERE [OrderId] = @order AND [Status] = 2",
            ("@order", orderId)));
        var customerId = await CustomerIdAsync(customer);
        await SetWalletCurrencyAsync(customerId, walletCurrency);
        var before = await WalletSnapshotAsync(customerId);
        var key = $"wallet-refund-currency-{walletCurrency}-{Guid.NewGuid():N}";

        using var response = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "IRR", amount = 20_000m, destination = "Wallet", reason = "currency conversion verification" }, key);
        await response.ExpectAsync(HttpStatusCode.OK, "credit wallet in its persisted account currency");
        var body = await response.JsonAsync();
        Assert.Equal("Succeeded", body.GetProperty("status").GetString());
        Assert.Equal(20_000m, body.GetProperty("amount").GetDecimal());
        Assert.Equal("IRR", body.GetProperty("currency").GetString());
        var refundId = body.GetProperty("id").GetGuid();

        await using (var verifyScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var loyalty = verifyScope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
            var account = await loyalty.Set<WalletAccount>().AsNoTracking().SingleAsync(item => item.UserId == customerId);
            Assert.Equal(walletCurrency, account.Currency);
            var movement = await loyalty.Set<WalletTransaction>().AsNoTracking()
                .SingleAsync(item => item.IdempotencyKey == $"refund:{key}");
            Assert.Equal(expectedWalletCredit, movement.Amount);
            Assert.Equal(customerId, movement.UserId);
            Assert.Equal(WalletTransactionKind.Refund, movement.Kind);

            var payments = verifyScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var persistedRefund = await payments.Set<Refund>().AsNoTracking()
                .SingleAsync(item => item.OrderId == orderId && item.IdempotencyKey == key);
            Assert.Equal(refundId, persistedRefund.Id.Value);
            Assert.Equal(20_000m, persistedRefund.Amount);
            Assert.Equal("IRR", persistedRefund.Currency);
        }

        var after = await WalletSnapshotAsync(customerId);
        Assert.Equal(expectedWalletCredit, after.Balance - before.Balance);
        Assert.Equal(before.Count + 1, after.Count);
        Assert.Equal(expectedWalletCredit, after.LedgerTotal - before.LedgerTotal);
        Assert.Equal(103_450m, await RefundableBalanceAsync(orderId));

        using var replay = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "IRR", amount = 20_000m, destination = "Wallet", reason = "same refund replay" }, key);
        await replay.ExpectAsync(HttpStatusCode.OK, "replay the completed wallet refund");
        Assert.Equal(refundId, (await replay.JsonAsync()).GetProperty("id").GetGuid());
        var final = await WalletSnapshotAsync(customerId);
        Assert.Equal(after.Balance, final.Balance);
        Assert.Equal(after.Count, final.Count);
    }

    [Fact]
    public async Task A_partial_irr_gateway_refund_uses_the_persisted_amount_and_keeps_the_remaining_cap()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        Assert.Equal(1, await Sql.StatementAsync(
            "UPDATE [Payments].[PaymentTransactions] SET [Amount] = 123450, [Currency] = N'IRR' WHERE [OrderId] = @order AND [Status] = 2",
            ("@order", orderId)));
        var paymentToken = await PaymentTokenForOrderAsync(orderId);
        var key = $"gateway-partial-irr-{Guid.NewGuid():N}";
        var control = new RefundConcurrencyControl();
        using var factory = new RefundConcurrencyApiFactory(control);
        using var client = factory.CreateClient();
        var admin = new Session(client, _fixture.BackOffice.AccessToken);

        try
        {
            var refundTask = admin.PostJsonAsync("/api/payments/refunds",
                new { orderId, currency = "IRR", amount = 20_000m, destination = "Gateway", reason = "partial IRR refund" }, key);
            await control.GatewayEntered.WaitAsync(TimeSpan.FromSeconds(30));
            var intent = Assert.IsType<RefundIntentSnapshot>(control.GatewayIntentAtEntry);
            Assert.Equal(orderId, intent.OrderId);
            Assert.Equal(20_000m, intent.Amount);
            Assert.Equal("IRR", intent.Currency);
            Assert.Equal(RefundStatus.Requested, intent.Status);
            Assert.Equal(PaymentTransactionStatus.Succeeded, intent.SourcePaymentStatus);
            Assert.Equal(new GatewayRefundCall(paymentToken, 20_000m), control.GatewayRefundAtEntry);
            Assert.Equal(1, control.GatewayRefundCalls);
            control.ReleaseGateway();
            using var response = await refundTask;
            await response.ExpectAsync(HttpStatusCode.OK, "complete the partial gateway refund");
            var body = await response.JsonAsync();
            Assert.Equal(20_000m, body.GetProperty("amount").GetDecimal());
            Assert.Equal("IRR", body.GetProperty("currency").GetString());
            Assert.Equal("Succeeded", body.GetProperty("status").GetString());
            Assert.Equal(103_450m, await RefundableBalanceAsync(orderId));

            using var replay = await admin.PostJsonAsync("/api/payments/refunds",
                new { orderId, currency = "IRR", amount = 20_000m, destination = "Gateway", reason = "replay" }, key);
            await replay.ExpectAsync(HttpStatusCode.OK, "read the completed partial refund");
            Assert.Equal(body.GetProperty("id").GetGuid(), (await replay.JsonAsync()).GetProperty("id").GetGuid());
            Assert.Equal(1, control.GatewayRefundCalls);
        }
        finally
        {
            control.ReleaseGateway();
        }
    }

    [Fact]
    public async Task A_pending_refund_blocks_a_second_request_for_the_same_payment()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var paymentToken = await PaymentTokenForOrderAsync(orderId);
        var (paymentId, _, currency) = await PaymentDetailsAsync(paymentToken);
        var customerId = await CustomerIdAsync(customer);
        var control = new RefundConcurrencyControl();
        using var factory = new RefundConcurrencyApiFactory(control);
        using var client = factory.CreateClient();
        await using var firstScope = factory.Services.CreateAsyncScope();
        var firstService = firstScope.ServiceProvider.GetRequiredService<RefundService>();
        var firstKey = $"concurrent-refund-first-{Guid.NewGuid():N}";
        var firstTask = firstService.RefundAsync(orderId, 1m, RefundDestination.Gateway, "first concurrent refund",
            currency, firstKey, CancellationToken.None);

        try
        {
            await control.GatewayEntered.WaitAsync(TimeSpan.FromSeconds(30));
            await using var secondScope = factory.Services.CreateAsyncScope();
            var secondService = secondScope.ServiceProvider.GetRequiredService<RefundService>();
            var second = await secondService.RegisterAsync(orderId, 1m, RefundDestination.Gateway, currency,
                "second concurrent refund", $"concurrent-refund-second-{Guid.NewGuid():N}", customerId,
                paymentId, CancellationToken.None);

            Assert.False(second.IsNew);
            Assert.Equal("payment.refund_in_progress", second.Outcome.ErrorCode);
            Assert.Null(second.Outcome.Refund);
            Assert.Equal(1, control.GatewayRefundCalls);
        }
        finally
        {
            control.ReleaseGateway();
            await firstTask;
        }

        var firstOutcome = await firstTask;
        Assert.True(firstOutcome.Succeeded);
        Assert.Equal(1, control.GatewayRefundCalls);
        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[Refunds] WHERE [PaymentTransactionId] = @payment",
            ("@payment", paymentId)));
    }

    [Fact]
    public async Task A_known_gateway_result_is_persisted_after_the_request_is_cancelled()
    {
        var (_, _, orderId, _) = await PaidBasketAsync(quantity: 1);
        var paymentToken = await PaymentTokenForOrderAsync(orderId);
        var (_, _, currency) = await PaymentDetailsAsync(paymentToken);
        var control = new RefundConcurrencyControl();
        control.IgnoreGatewayCancellation();
        control.MakeGatewayOutcomeSucceeded("confirmed-after-cancel");
        using var factory = new RefundConcurrencyApiFactory(control);
        using var client = factory.CreateClient();
        await using var scope = factory.Services.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<RefundService>();
        using var cancellation = new CancellationTokenSource();
        var refundTask = service.RefundAsync(orderId, 1m, RefundDestination.Gateway,
            "persist known result after cancellation", currency, $"cancelled-refund-{Guid.NewGuid():N}",
            cancellation.Token);

        await control.GatewayEntered.WaitAsync(TimeSpan.FromSeconds(30));
        cancellation.Cancel();
        control.ReleaseGateway();

        var outcome = await refundTask;
        Assert.True(outcome.Succeeded);
        Assert.Equal("confirmed-after-cancel", outcome.Refund?.Reference);
        Assert.Equal(RefundStatus.Succeeded, outcome.Refund?.Status);

        await using var verifyScope = factory.Services.CreateAsyncScope();
        var verifyPayments = verifyScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var persisted = await verifyPayments.Set<Refund>().AsNoTracking()
            .SingleAsync(refund => refund.Id == outcome.Refund!.Id);
        Assert.Equal(RefundStatus.Succeeded, persisted.Status);
        Assert.Equal("confirmed-after-cancel", persisted.Reference);
    }

    [Fact]
    public async Task A_matching_gateway_result_does_not_accept_a_success_for_a_different_destination()
    {
        var (_, _, orderId, _) = await PaidBasketAsync(quantity: 1);
        var paymentToken = await PaymentTokenForOrderAsync(orderId);
        var (_, _, currency) = await PaymentDetailsAsync(paymentToken);
        var control = new RefundConcurrencyControl();
        control.MakeGatewayOutcomeSucceeded("shared-reference");
        using var factory = new RefundConcurrencyApiFactory(control);
        using var client = factory.CreateClient();
        await using var scope = factory.Services.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<RefundService>();
        var refundTask = service.RefundAsync(orderId, 1m, RefundDestination.Gateway,
            "do not accept wallet completion as gateway result", currency,
            $"destination-mismatch-refund-{Guid.NewGuid():N}", CancellationToken.None);
        var completedAt = DateTimeOffset.UtcNow;

        try
        {
            await control.GatewayEntered.WaitAsync(TimeSpan.FromSeconds(30));
            var intent = Assert.IsType<RefundIntentSnapshot>(control.GatewayIntentAtEntry);
            await using var competingScope = factory.Services.CreateAsyncScope();
            var payments = competingScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var persisted = await payments.Set<Refund>()
                .SingleAsync(refund => refund.Id == RefundId.From(intent.RefundId));
            persisted.RouteToWalletFallback("concurrent wallet completion");
            persisted.Complete("shared-reference", completedAt);
            await payments.SaveChangesAsync();
        }
        finally
        {
            control.ReleaseGateway();
        }

        var outcome = await refundTask;
        Assert.False(outcome.Succeeded);
        Assert.Equal(RefundCompletionService.Pending, outcome.ErrorCode);
        Assert.Null(outcome.Refund);

        await using var verifyScope = factory.Services.CreateAsyncScope();
        var verifyPayments = verifyScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var finalRefund = await verifyPayments.Set<Refund>().AsNoTracking()
            .SingleAsync(refund => refund.Id == RefundId.From(control.GatewayIntentAtEntry!.RefundId));
        Assert.Equal(RefundStatus.Succeeded, finalRefund.Status);
        Assert.Equal(RefundDestination.Wallet, finalRefund.Destination);
        Assert.Equal("shared-reference", finalRefund.Reference);
        Assert.Equal(completedAt, finalRefund.CompletedAt);
    }

    [Fact]
    public async Task A_matching_gateway_result_uses_the_domain_reference_normalization()
    {
        var (_, _, orderId, _) = await PaidBasketAsync(quantity: 1);
        var paymentToken = await PaymentTokenForOrderAsync(orderId);
        var (_, _, currency) = await PaymentDetailsAsync(paymentToken);
        var control = new RefundConcurrencyControl();
        control.MakeGatewayOutcomeSucceeded("  shared-reference  ");
        using var factory = new RefundConcurrencyApiFactory(control);
        using var client = factory.CreateClient();
        await using var scope = factory.Services.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<RefundService>();
        var refundTask = service.RefundAsync(orderId, 1m, RefundDestination.Gateway,
            "normalize matching gateway reference", currency,
            $"normalized-reference-refund-{Guid.NewGuid():N}", CancellationToken.None);

        try
        {
            await control.GatewayEntered.WaitAsync(TimeSpan.FromSeconds(30));
            var intent = Assert.IsType<RefundIntentSnapshot>(control.GatewayIntentAtEntry);
            await using var competingScope = factory.Services.CreateAsyncScope();
            var payments = competingScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var persisted = await payments.Set<Refund>()
                .SingleAsync(refund => refund.Id == RefundId.From(intent.RefundId));
            persisted.Complete("shared-reference", DateTimeOffset.UtcNow);
            await payments.SaveChangesAsync();
        }
        finally
        {
            control.ReleaseGateway();
        }

        var outcome = await refundTask;
        Assert.True(outcome.Succeeded);
        Assert.Equal(RefundStatus.Succeeded, outcome.Refund?.Status);
        Assert.Equal("shared-reference", outcome.Refund?.Reference);
    }

    [Fact]
    public async Task A_late_gateway_result_cannot_overwrite_a_newer_persisted_refund_result()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var paymentToken = await PaymentTokenForOrderAsync(orderId);
        var (_, _, currency) = await PaymentDetailsAsync(paymentToken);
        var control = new RefundConcurrencyControl();
        using var factory = new RefundConcurrencyApiFactory(control);
        using var client = factory.CreateClient();
        await using var firstScope = factory.Services.CreateAsyncScope();
        var firstService = firstScope.ServiceProvider.GetRequiredService<RefundService>();
        var firstTask = firstService.RefundAsync(orderId, 1m, RefundDestination.Gateway,
            "late result must not overwrite", currency, $"late-refund-{Guid.NewGuid():N}", CancellationToken.None);
        var competingReference = $"competing-{Guid.NewGuid():N}";
        var competingCompletedAt = DateTimeOffset.UtcNow;

        try
        {
            await control.GatewayEntered.WaitAsync(TimeSpan.FromSeconds(30));
            var intent = Assert.IsType<RefundIntentSnapshot>(control.GatewayIntentAtEntry);
            await using var competingScope = factory.Services.CreateAsyncScope();
            var payments = competingScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var persisted = await payments.Set<Refund>()
                .SingleAsync(refund => refund.Id == RefundId.From(intent.RefundId));
            persisted.Complete(competingReference, competingCompletedAt);
            await payments.SaveChangesAsync();
        }
        finally
        {
            control.ReleaseGateway();
        }

        var firstOutcome = await firstTask;
        Assert.False(firstOutcome.Succeeded);
        Assert.Equal(RefundCompletionService.Pending, firstOutcome.ErrorCode);
        Assert.Null(firstOutcome.Refund);
        Assert.Equal(1, control.GatewayRefundCalls);

        await using var verifyScope = factory.Services.CreateAsyncScope();
        var verifyPayments = verifyScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var finalRefund = await verifyPayments.Set<Refund>().AsNoTracking()
            .SingleAsync(refund => refund.Id == RefundId.From(control.GatewayIntentAtEntry!.RefundId));
        Assert.Equal(RefundStatus.Succeeded, finalRefund.Status);
        Assert.Equal(competingReference, finalRefund.Reference);
        Assert.Equal(competingCompletedAt, finalRefund.CompletedAt);
    }

    [Fact]
    public async Task Inexact_refund_conversion_keeps_the_intent_reserved_without_a_wallet_movement()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        Assert.Equal(1, await Sql.StatementAsync(
            "UPDATE [Payments].[PaymentTransactions] SET [Amount] = 123450, [Currency] = N'IRR' WHERE [OrderId] = @order AND [Status] = 2",
            ("@order", orderId)));
        var customerId = await CustomerIdAsync(customer);
        await SetWalletCurrencyAsync(customerId, "TOM");
        var before = await WalletSnapshotAsync(customerId);
        var key = $"wallet-refund-inexact-{Guid.NewGuid():N}";

        using var response = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "IRR", amount = 20_001.23m, destination = "Wallet", reason = "must not round to wallet currency" }, key);
        await response.ExpectAsync(HttpStatusCode.OK, "retain a non-representable conversion as an open intent");
        var body = await response.JsonAsync();
        Assert.Equal("Requested", body.GetProperty("status").GetString());
        Assert.Equal(20_001.23m, body.GetProperty("amount").GetDecimal());
        Assert.Equal("IRR", body.GetProperty("currency").GetString());
        Assert.Equal(before, await WalletSnapshotAsync(customerId));
        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[Refunds] WHERE [OrderId] = @order AND [IdempotencyKey] = @key AND [Status] = 1 AND [Amount] = 20001.23",
            ("@order", orderId), ("@key", key)));
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Loyalty].[WalletTransactions] WHERE [IdempotencyKey] = @key",
            ("@key", $"refund:{key}")));
    }

    [Fact]
    public async Task A_new_refund_requires_the_source_currency_and_rejects_a_mismatched_claim_before_effects()
    {
        var (_, _, orderId, _) = await PaidBasketAsync(quantity: 1);
        var mismatchKey = $"refund-currency-mismatch-{Guid.NewGuid():N}";
        using var mismatch = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "TOM", amount = 1m, destination = "Wallet", reason = "wrong unit claim" }, mismatchKey);
        await mismatch.ExpectAsync(HttpStatusCode.Conflict, "reject a currency that differs from the persisted payment");
        Assert.Equal("payment.refund_currency_mismatch", await mismatch.ProblemCodeAsync());

        var missingKey = $"refund-currency-missing-{Guid.NewGuid():N}";
        using var missing = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, amount = 1m, destination = "Wallet", reason = "legacy unqualified amount" }, missingKey);
        await missing.ExpectAsync(HttpStatusCode.BadRequest, "require an explicit currency for a new refund");
        Assert.Equal("payment.refund_currency_required", await missing.ProblemCodeAsync());
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[Refunds] WHERE [OrderId] = @order", ("@order", orderId)));
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Loyalty].[WalletTransactions] wallet INNER JOIN [Orders].[Orders] orders ON orders.[CustomerId] = wallet.[UserId] WHERE orders.[Id] = @order AND wallet.[Kind] = 1",
            ("@order", orderId)));
    }

    [Fact]
    public async Task A_duplicate_callback_creates_one_payment_one_invoice_and_one_sale()
    {
        // The order must still be awaiting payment: the gateway is retrying the callback for the
        // payment that was opened, not opening a second one.
        await TestData.EnsureSalesAccountsAsync(_fixture.Admin);
        var (productId, customer, orderId, channel) = await PendingBasketAsync(quantity: 2);
        var (token, signature) = await TestData.StartPaymentAsync(customer, orderId, channel);

        var callbacks = Enumerable.Range(0, 10)
            .Select(_ => TestData.ConfirmPaymentAsync(customer, token, signature))
            .ToArray();
        var answers = await Task.WhenAll(callbacks);
        foreach (var answer in answers)
            Assert.True(answer.StatusCode == HttpStatusCode.OK,
                $"a duplicate callback answered {(int)answer.StatusCode}: " +
                await answer.Content.ReadAsStringAsync());

        var transactions = await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order", ("@order", orderId));
        Assert.Equal(1L, transactions);

        var paidStatus = await Sql.ScalarAsync(
            // OrderStatus.Paid is 7; 3 is Processing, which a freshly paid order is not.
            "SELECT COUNT(*) FROM [Orders].[Orders] WHERE [Id] = @order AND [Status] = 7", ("@order", orderId));
        Assert.Equal(1m, paidStatus);

        var invoices = await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Accounting].[Invoices] WHERE [OrderId] = @order", ("@order", orderId));
        Assert.Equal(1L, invoices);

        // One invoice, one sales posting: a journal entry records the invoice it came from in
        // Source = 'invoice' plus the invoice id, so the pair is joined on that.
        var postings = await Sql.CountAsync(
            """
            SELECT COUNT(*) FROM [Accounting].[JournalEntries] entry
            WHERE entry.[Source] = N'invoice'
              AND entry.[SourceId] IN (SELECT invoice.[Id] FROM [Accounting].[Invoices] invoice
                                       WHERE invoice.[OrderId] = @order)
            """,
            ("@order", orderId));
        Assert.Equal(1L, postings);

        // Ten identical callbacks must release the held unit exactly once: the shelf drops by the
        // ordered quantity and the hold is gone, so a retried callback can never oversell (D-17).
        Assert.Equal(48m, await Sql.OnHandAsync(productId));
        Assert.Equal(0m, await Sql.ReservedAsync(productId));
    }

    [Fact]
    public async Task Callback_settles_a_toman_order_against_the_equivalent_irr_payment()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        await SetPendingOrderMoneyAsync(orderId, 12_345m, "TOM");
        var (token, signature) = await TestData.StartPaymentAsync(customer, orderId, channel);
        await SetPaymentMoneyAsync(token, 123_450m, "IRR");

        var response = await TestData.ConfirmPaymentAsync(customer, token, signature);
        await response.ExpectAsync(HttpStatusCode.OK, "settle TOM 12,345 with IRR 123,450");

        Assert.Equal(1m, await Sql.ScalarAsync(
            "SELECT COUNT(*) FROM [Orders].[Orders] WHERE [Id] = @order AND [Status] = 7", ("@order", orderId)));
        Assert.Equal(1m, await Sql.ScalarAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] WHERE [Token] = @token AND [Amount] = 123450 AND [Currency] = N'IRR' AND [Status] = 2",
            ("@token", token)));
    }

    [Fact]
    public async Task Callback_rejects_an_irr_payment_with_the_unconverted_toman_number()
    {
        var (productId, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        await SetPendingOrderMoneyAsync(orderId, 12_345m, "TOM");
        var (token, signature) = await TestData.StartPaymentAsync(customer, orderId, channel);
        await SetPaymentMoneyAsync(token, 12_345m, "IRR");

        var response = await TestData.ConfirmPaymentAsync(customer, token, signature);
        await response.ExpectAsync(HttpStatusCode.Conflict, "reject IRR 12,345 for TOM 12,345");

        Assert.Equal(1m, await Sql.ScalarAsync(
            "SELECT COUNT(*) FROM [Orders].[Orders] WHERE [Id] = @order AND [Status] = 2", ("@order", orderId)));
        Assert.Equal(0m, await Sql.ScalarAsync(
            "SELECT COUNT(*) FROM [Accounting].[Invoices] WHERE [OrderId] = @order", ("@order", orderId)));
        Assert.Equal(50m, await Sql.OnHandAsync(productId));
        Assert.Equal(1m, await Sql.ReservedAsync(productId));
        Assert.Equal(1m, await Sql.ScalarAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] WHERE [Token] = @token AND [Status] = 1",
            ("@token", token)));
    }

    [Fact]
    public async Task Callback_settles_an_irr_order_without_converting_its_amount_twice()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        await SetPendingOrderMoneyAsync(orderId, 123_450m, "IRR");
        var (token, signature) = await TestData.StartPaymentAsync(customer, orderId, channel);

        var response = await TestData.ConfirmPaymentAsync(customer, token, signature);
        await response.ExpectAsync(HttpStatusCode.OK, "settle IRR 123,450 with IRR 123,450");

        Assert.Equal(1m, await Sql.ScalarAsync(
            "SELECT COUNT(*) FROM [Orders].[Orders] WHERE [Id] = @order AND [Status] = 7", ("@order", orderId)));
        Assert.Equal(1m, await Sql.ScalarAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] WHERE [Token] = @token AND [Amount] = 123450 AND [Currency] = N'IRR' AND [Status] = 2",
            ("@token", token)));
    }

    [Fact]
    public async Task Verification_worker_transfers_the_irr_amount_and_currency_to_the_real_settler()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        await SetPendingOrderMoneyAsync(orderId, 123_450m, "IRR");
        var (token, _) = await TestData.StartPaymentAsync(customer, orderId, channel);
        await Sql.StatementAsync(
            "UPDATE [Payments].[PaymentTransactions] SET [CreatedAt] = @createdAt WHERE [Token] = @token",
            ("@createdAt", DateTimeOffset.UtcNow.AddDays(-10)), ("@token", token));

        using var response = await _fixture.Admin.Client.PostAsync("/api/payments/verify-pending", null);
        await response.ExpectAsync(HttpStatusCode.OK, "verify and settle the pending IRR payment");

        Assert.Equal(1m, await Sql.ScalarAsync(
            "SELECT COUNT(*) FROM [Orders].[Orders] WHERE [Id] = @order AND [Status] = 7", ("@order", orderId)));
        Assert.Equal(1m, await Sql.ScalarAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] WHERE [Token] = @token AND [Amount] = 123450 AND [Currency] = N'IRR' AND [Status] = 2",
            ("@token", token)));
    }

    [Fact]
    public async Task Callback_does_not_treat_its_own_order_commit_as_a_second_payment_after_payments_rollback()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        var (token, signature) = await TestData.StartPaymentAsync(customer, orderId, channel);
        var (paymentId, _, _) = await PaymentDetailsAsync(token);
        var control = new RefundConcurrencyControl();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        using var client = factory.CreateClient();
        var callbackSession = new Session(client, customer.AccessToken);
        var trigger = $"TR_TestFailPaymentCommit_{Guid.NewGuid():N}";

        await InstallPaymentSuccessFailureTriggerAsync(trigger, paymentId);
        try
        {
            using var firstAttempt = await TestData.ConfirmPaymentAsync(callbackSession, token, signature);
            Assert.Equal(HttpStatusCode.InternalServerError, firstAttempt.StatusCode);
        }
        finally
        {
            await RemovePaymentFailureTriggerAsync(trigger);
        }

        var afterCut = await ReadSettlementCutAsync(orderId, paymentId, token);
        Assert.Equal("Paid", afterCut.OrderStatus);
        Assert.Equal(paymentId, afterCut.SettledPaymentTransactionId);
        Assert.Equal(PaymentTransactionStatus.Pending, afterCut.PaymentStatus);
        Assert.Equal(1L, afterCut.PaymentTimelineRows);
        Assert.Equal(1L, afterCut.ExactTokenActorRows);
        Assert.Equal(0L, afterCut.RefundRows);
        Assert.Equal(0, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);

        control.MakeWalletOutcomeUnknown();
        var replayTask = TestData.ConfirmPaymentAsync(callbackSession, token, signature);
        var replayOrWallet = await Task.WhenAny(replayTask, control.WalletEntered).WaitAsync(TimeSpan.FromSeconds(30));
        if (replayOrWallet == control.WalletEntered)
            control.ReleaseWallet();
        using var replay = await replayTask;
        var claimsOverpayment = false;
        if (replay.IsSuccessStatusCode)
            claimsOverpayment = (await replay.JsonAsync()).GetProperty("overpaid").GetBoolean();
        var afterReplay = await ReadSettlementCutAsync(orderId, paymentId, token);
        var safe = !claimsOverpayment
            && afterReplay.PaymentStatus == PaymentTransactionStatus.Succeeded
            && afterReplay.SettledPaymentTransactionId == paymentId
            && afterReplay.RefundRows == 0
            && control.WalletRefundCalls == 0
            && control.GatewayRefundCalls == 0;

        Assert.True(safe,
            $"Expected an unresolved same-attempt replay with no refund. Observed callbackOverpaid={claimsOverpayment}, " +
            $"paymentStatus={afterReplay.PaymentStatus}, refundRows={afterReplay.RefundRows}, " +
            $"walletCalls={control.WalletRefundCalls}, gatewayCalls={control.GatewayRefundCalls}.");
    }

    [Fact]
    public async Task Callback_and_verification_worker_racing_the_same_payment_keep_one_orders_attribution()
    {
        var (productId, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        var (token, signature) = await TestData.StartPaymentAsync(customer, orderId, channel);
        var (paymentId, _, _) = await PaymentDetailsAsync(token);
        Assert.Equal(1, await Sql.StatementAsync(
            "UPDATE [Payments].[PaymentTransactions] SET [CreatedAt] = @createdAt WHERE [Token] = @token",
            ("@createdAt", DateTimeOffset.UtcNow.AddDays(-10)), ("@token", token)));

        var control = new RefundConcurrencyControl();
        control.HoldVerification();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        using var client = factory.CreateClient();
        var callbackSession = new Session(client, customer.AccessToken);
        await using var workerScope = factory.Services.CreateAsyncScope();
        var workerServices = workerScope.ServiceProvider;
        var verification = PaymentVerificationWorker.VerifyPendingAsync(workerServices,
            workerServices.GetRequiredService<IOptions<PaymentsOptions>>().Value, CancellationToken.None);
        try
        {
            // The worker has read the pending candidate but is paused before gateway verification.
            // Let the callback commit first, then release the stale worker to re-read under its lock.
            await control.VerificationEntered.WaitAsync(TimeSpan.FromSeconds(30));
            using var callbackResponse = await TestData.ConfirmPaymentAsync(callbackSession, token, signature);
            await callbackResponse.ExpectAsync(HttpStatusCode.OK, "settle the same verified attempt through callback");
            control.ReleaseVerification();
            Assert.Equal(0, await verification);
        }
        finally
        {
            control.ReleaseVerification();
        }

        var snapshot = await ReadSettlementCutAsync(orderId, paymentId, token);
        Assert.Equal("Paid", snapshot.OrderStatus);
        Assert.Equal(paymentId, snapshot.SettledPaymentTransactionId);
        Assert.Equal(PaymentTransactionStatus.Succeeded, snapshot.PaymentStatus);
        Assert.Equal(1L, snapshot.PaymentTimelineRows);
        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Accounting].[Invoices] WHERE [OrderId] = @order", ("@order", orderId)));
        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Inventory].[StockLedgerEntries] WHERE [ProductId] = @product AND [Reference] = @reference",
            ("@product", productId), ("@reference", $"Order {orderId:N}")));
        Assert.Equal(0L, snapshot.RefundRows);
        Assert.Equal(0, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);
    }

    [Fact]
    public async Task Concurrent_distinct_payment_ids_cannot_both_win_orders_settlement_attribution()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        var first = await TestData.StartPaymentAsync(customer, orderId, channel);
        var second = await CreateAdditionalAcceptedPaymentAsync(orderId, channel, first.Token);
        var (firstId, firstAmount, firstCurrency) = await PaymentDetailsAsync(first.Token);
        var (secondId, secondAmount, secondCurrency) = await PaymentDetailsAsync(second.Token);
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<(Guid PaymentId, OrderPaymentSettlementResult Result)> AttemptAsync(
            Guid paymentId, decimal amount, string currency, string token)
        {
            await start.Task;
            await using var scope = _fixture.Factory.Services.CreateAsyncScope();
            var settler = scope.ServiceProvider.GetRequiredService<IOrderPaymentSettler>();
            var result = await settler.MarkPaidAsync(orderId, paymentId, amount, currency, token, CancellationToken.None);
            return (paymentId, result);
        }

        var firstAttempt = AttemptAsync(firstId, firstAmount, firstCurrency, first.Token);
        var secondAttempt = AttemptAsync(secondId, secondAmount, secondCurrency, second.Token);
        start.TrySetResult();
        var results = await Task.WhenAll(firstAttempt, secondAttempt);

        var winner = Assert.Single(results,
            result => result.Result == OrderPaymentSettlementResult.SettledByThisPayment);
        Assert.Single(results, result => result.Result == OrderPaymentSettlementResult.AlreadySettledByDifferentPayment);
        await using var readScope = _fixture.Factory.Services.CreateAsyncScope();
        var reader = readScope.ServiceProvider.GetRequiredService<IOrderPaymentReader>();
        var order = await reader.GetAsync(orderId, null);
        Assert.NotNull(order?.SettledPaymentTransactionId);
        Assert.Equal(winner.PaymentId, order!.SettledPaymentTransactionId);
        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Orders].[Orders] WHERE [Id] = @order AND [SettledPaymentTransactionId] IS NOT NULL",
            ("@order", orderId)));
        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Accounting].[Invoices] WHERE [OrderId] = @order", ("@order", orderId)));
        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Inventory].[StockLedgerEntries] WHERE [Reference] = @reference",
            ("@reference", $"Order {orderId:N}")));
    }

    [Fact]
    public async Task Verification_worker_does_not_treat_its_own_order_commit_as_a_second_payment_after_payments_save_failure()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        var (token, _) = await TestData.StartPaymentAsync(customer, orderId, channel);
        var (paymentId, _, _) = await PaymentDetailsAsync(token);
        Assert.Equal(1, await Sql.StatementAsync(
            "UPDATE [Payments].[PaymentTransactions] SET [CreatedAt] = @createdAt WHERE [Token] = @token",
            ("@createdAt", DateTimeOffset.UtcNow.AddDays(-10)), ("@token", token)));

        var control = new RefundConcurrencyControl();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        _ = factory.CreateClient(); // Start the isolated host; the hosted sweep itself is disabled.
        var trigger = $"TR_TestFailPaymentCommit_{Guid.NewGuid():N}";
        await InstallPaymentSuccessFailureTriggerAsync(trigger, paymentId);
        try
        {
            await using var initialScope = factory.Services.CreateAsyncScope();
            var settings = initialScope.ServiceProvider.GetRequiredService<IOptions<PaymentsOptions>>().Value;
            await Assert.ThrowsAsync<DbUpdateException>(() => PaymentVerificationWorker.VerifyPendingAsync(
                initialScope.ServiceProvider, settings, CancellationToken.None));
        }
        finally
        {
            await RemovePaymentFailureTriggerAsync(trigger);
        }

        var afterCut = await ReadSettlementCutAsync(orderId, paymentId, token);
        Assert.Equal("Paid", afterCut.OrderStatus);
        Assert.Equal(paymentId, afterCut.SettledPaymentTransactionId);
        Assert.Equal(PaymentTransactionStatus.Pending, afterCut.PaymentStatus);
        Assert.Equal(1L, afterCut.PaymentTimelineRows);
        Assert.Equal(1L, afterCut.ExactTokenActorRows);
        Assert.Equal(0L, afterCut.RefundRows);
        Assert.Equal(0, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);

        control.MakeWalletOutcomeUnknown();
        await using var retryScope = factory.Services.CreateAsyncScope();
        var retryServices = retryScope.ServiceProvider;
        var retrySettings = retryServices.GetRequiredService<IOptions<PaymentsOptions>>().Value;
        var retryTask = PaymentVerificationWorker.VerifyPendingAsync(retryServices, retrySettings,
            CancellationToken.None);
        var retryOrWallet = await Task.WhenAny(retryTask, control.WalletEntered).WaitAsync(TimeSpan.FromSeconds(30));
        if (retryOrWallet == control.WalletEntered)
            control.ReleaseWallet();
        await retryTask;

        var afterRetry = await ReadSettlementCutAsync(orderId, paymentId, token);
        var safe = afterRetry.PaymentStatus == PaymentTransactionStatus.Succeeded
            && afterRetry.SettledPaymentTransactionId == paymentId
            && afterRetry.RefundRows == 0
            && control.WalletRefundCalls == 0
            && control.GatewayRefundCalls == 0;
        Assert.True(safe,
            $"Expected an unresolved same-attempt verification with no refund. Observed " +
            $"paymentStatus={afterRetry.PaymentStatus}, refundRows={afterRetry.RefundRows}, " +
            $"walletCalls={control.WalletRefundCalls}, gatewayCalls={control.GatewayRefundCalls}.");
    }

    [Fact]
    public async Task Callback_keeps_a_paid_legacy_order_without_payment_attribution_unresolved()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        var (token, signature) = await TestData.StartPaymentAsync(customer, orderId, channel);
        var (paymentId, _, _) = await PaymentDetailsAsync(token);
        await SeedPaidOrderWithoutPaymentAttributionAsync(orderId);
        var before = await ReadSettlementCutAsync(orderId, paymentId, token);
        Assert.Equal("Paid", before.OrderStatus);
        Assert.Null(before.SettledPaymentTransactionId);
        Assert.Equal(PaymentTransactionStatus.Pending, before.PaymentStatus);
        Assert.Equal(1L, before.PaymentTimelineRows);
        Assert.Equal(0L, before.ExactTokenActorRows);
        Assert.Equal(0L, before.RefundRows);

        var control = new RefundConcurrencyControl();
        control.MakeWalletOutcomeUnknown();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        using var client = factory.CreateClient();
        var callbackSession = new Session(client, customer.AccessToken);
        var attempt = TestData.ConfirmPaymentAsync(callbackSession, token, signature);
        var attemptOrWallet = await Task.WhenAny(attempt, control.WalletEntered).WaitAsync(TimeSpan.FromSeconds(30));
        if (attemptOrWallet == control.WalletEntered)
            control.ReleaseWallet();
        using var response = await attempt;
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal("review", (await response.JsonAsync()).GetProperty("status").GetString());
        var claimsOverpayment = response.IsSuccessStatusCode
            && (await response.JsonAsync()).GetProperty("overpaid").GetBoolean();
        var after = await ReadSettlementCutAsync(orderId, paymentId, token);
        var safe = !claimsOverpayment
            && after.PaymentStatus == PaymentTransactionStatus.Succeeded
            && after.SettledPaymentTransactionId is null
            && await Sql.CountAsync("SELECT COUNT(*) FROM [Payments].[GatewayCallbacks] WHERE [Token] = @token AND [Outcome] = N'settlement:attribution-unresolved'", ("@token", token)) == 1
            && after.RefundRows == 0
            && control.WalletRefundCalls == 0
            && control.GatewayRefundCalls == 0;
        Assert.True(safe,
            $"Expected an unattributed legacy payment to remain review-only. Observed callbackOverpaid={claimsOverpayment}, " +
            $"paymentStatus={after.PaymentStatus}, refundRows={after.RefundRows}, " +
            $"walletCalls={control.WalletRefundCalls}, gatewayCalls={control.GatewayRefundCalls}.");

        using var replay = await TestData.ConfirmPaymentAsync(callbackSession, token, signature);
        Assert.Equal(HttpStatusCode.Accepted, replay.StatusCode);
        Assert.Equal("review", (await replay.JsonAsync()).GetProperty("status").GetString());
        var afterReplay = await ReadSettlementCutAsync(orderId, paymentId, token);
        Assert.Null(afterReplay.SettledPaymentTransactionId);
        Assert.Equal(PaymentTransactionStatus.Succeeded, afterReplay.PaymentStatus);
        Assert.Equal(0L, afterReplay.RefundRows);
        Assert.Equal(0, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);
    }

    [Fact]
    public async Task Verification_worker_keeps_a_paid_legacy_order_without_payment_attribution_unresolved()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        var (token, _) = await TestData.StartPaymentAsync(customer, orderId, channel);
        var (paymentId, _, _) = await PaymentDetailsAsync(token);
        Assert.Equal(1, await Sql.StatementAsync(
            "UPDATE [Payments].[PaymentTransactions] SET [CreatedAt] = @createdAt WHERE [Token] = @token",
            ("@createdAt", DateTimeOffset.UtcNow.AddDays(-10)), ("@token", token)));
        await SeedPaidOrderWithoutPaymentAttributionAsync(orderId);
        var before = await ReadSettlementCutAsync(orderId, paymentId, token);
        Assert.Equal("Paid", before.OrderStatus);
        Assert.Null(before.SettledPaymentTransactionId);
        Assert.Equal(PaymentTransactionStatus.Pending, before.PaymentStatus);
        Assert.Equal(1L, before.PaymentTimelineRows);
        Assert.Equal(0L, before.ExactTokenActorRows);
        Assert.Equal(0L, before.RefundRows);

        var control = new RefundConcurrencyControl();
        control.MakeWalletOutcomeUnknown();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        _ = factory.CreateClient(); // Start only the isolated host; this invokes the worker method directly below.
        await using var scope = factory.Services.CreateAsyncScope();
        var settings = scope.ServiceProvider.GetRequiredService<IOptions<PaymentsOptions>>().Value;
        var verification = PaymentVerificationWorker.VerifyPendingAsync(scope.ServiceProvider, settings,
            CancellationToken.None);
        var verificationOrWallet = await Task.WhenAny(verification, control.WalletEntered)
            .WaitAsync(TimeSpan.FromSeconds(30));
        if (verificationOrWallet == control.WalletEntered)
            control.ReleaseWallet();
        await verification;

        var after = await ReadSettlementCutAsync(orderId, paymentId, token);
        var reviewOutcomes = await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[GatewayCallbacks] WHERE [Token] = @token AND [Outcome] = N'settlement:attribution-unresolved'",
            ("@token", token));
        var safe = after.PaymentStatus == PaymentTransactionStatus.Succeeded
            && after.SettledPaymentTransactionId is null
            && reviewOutcomes == 1
            && after.RefundRows == 0
            && control.WalletRefundCalls == 0
            && control.GatewayRefundCalls == 0;
        Assert.True(safe,
            $"Expected an unattributed legacy verification to remain review-only. Observed " +
            $"paymentStatus={after.PaymentStatus}, refundRows={after.RefundRows}, " +
            $"walletCalls={control.WalletRefundCalls}, gatewayCalls={control.GatewayRefundCalls}.");

        await using var replayScope = factory.Services.CreateAsyncScope();
        var replayServices = replayScope.ServiceProvider;
        var replayCount = await PaymentVerificationWorker.VerifyPendingAsync(replayServices,
            replayServices.GetRequiredService<IOptions<PaymentsOptions>>().Value, CancellationToken.None);
        Assert.Equal(0, replayCount);
        Assert.Equal(PaymentTransactionStatus.Succeeded,
            (await ReadSettlementCutAsync(orderId, paymentId, token)).PaymentStatus);
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[Refunds] WHERE [OrderId] = @order", ("@order", orderId)));
    }

    [Fact]
    public async Task Verification_worker_commits_the_second_payment_and_refund_intent_before_wallet_credit()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        await SetPendingOrderMoneyAsync(orderId, 12_345m, "TOM");
        var first = await TestData.StartPaymentAsync(customer, orderId, channel);
        var second = await CreateAdditionalAcceptedPaymentAsync(orderId, channel, first.Token);
        await (await TestData.ConfirmPaymentAsync(customer, first.Token, first.Signature))
            .ExpectAsync(HttpStatusCode.OK, "settle first payment before worker verification");
        Assert.Equal(1, await Sql.StatementAsync(
            "UPDATE [Payments].[PaymentTransactions] SET [CreatedAt] = @createdAt WHERE [Token] = @token AND [Status] = 1",
            ("@createdAt", DateTimeOffset.UtcNow.AddDays(-10)), ("@token", second.Token)));

        Guid secondPaymentId;
        decimal secondAmount;
        string secondCurrency;
        await using (var readScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var payments = readScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var secondPayment = await payments.Set<PaymentTransaction>().AsNoTracking()
                .SingleAsync(item => item.Token == second.Token);
            secondPaymentId = secondPayment.Id.Value;
            secondAmount = secondPayment.Amount;
            secondCurrency = secondPayment.Currency;
        }

        var control = new RefundConcurrencyControl();
        using var factory = new RefundConcurrencyApiFactory(control);
        using var client = factory.CreateClient();
        var admin = new Session(client, _fixture.Admin.AccessToken);
        try
        {
            var verifyTask = admin.Client.PostAsync("/api/payments/verify-pending", null);
            await control.WalletEntered.WaitAsync(TimeSpan.FromSeconds(30));
            var visible = Assert.IsType<RefundIntentSnapshot>(control.WalletIntentAtEntry);
            Assert.Equal(orderId, visible.OrderId);
            Assert.Equal(secondPaymentId, visible.PaymentTransactionId);
            Assert.Equal(secondAmount, visible.Amount);
            Assert.Equal(secondCurrency, visible.Currency);
            Assert.Equal(RefundStatus.Requested, visible.Status);
            Assert.Equal(PaymentTransactionStatus.Succeeded, visible.SourcePaymentStatus);
            Assert.Equal("verified:overpaid:refund-requested", visible.CallbackOutcome);
            Assert.Equal(new PaymentVerifyCall(second.Token, secondAmount), factory.LastGatewayVerify);
            Assert.Equal(1, control.WalletRefundCalls);

            control.ReleaseWallet();
            using var response = await verifyTask;
            await response.ExpectAsync(HttpStatusCode.OK, "finish verification after wallet processing");
            await using var verifyScope = factory.Services.CreateAsyncScope();
            var db = verifyScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var refund = await db.Set<Refund>().AsNoTracking()
                .SingleAsync(item => item.PaymentTransactionId == secondPaymentId);
            Assert.Equal(RefundStatus.Succeeded, refund.Status);
            Assert.Equal(secondAmount, refund.Amount);
            Assert.Equal(secondCurrency, refund.Currency);
        }
        finally
        {
            control.ReleaseWallet();
        }
    }

    [Fact]
    public async Task Callback_registration_conflict_stops_new_refunds_until_the_payment_is_reconciled()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        var first = await TestData.StartPaymentAsync(customer, orderId, channel);
        var second = await CreateAdditionalAcceptedPaymentAsync(orderId, channel, first.Token);
        await (await TestData.ConfirmPaymentAsync(customer, first.Token, first.Signature))
            .ExpectAsync(HttpStatusCode.OK, "settle the first payment before the duplicate callback");
        var (secondPaymentId, secondAmount, secondCurrency) = await PaymentDetailsAsync(second.Token);

        var (_, _, otherOrderId, _) = await PaidBasketAsync(quantity: 1);
        await SeedRequestedRefundAsync(otherOrderId, 1m, secondCurrency, $"overpay:{second.Token}");

        var control = new RefundConcurrencyControl();
        using var factory = new RefundConcurrencyApiFactory(control);
        using var client = factory.CreateClient();
        var callbackSession = new Session(client, customer.AccessToken);
        var backOfficeSession = new Session(client, _fixture.BackOffice.AccessToken);
        using (var response = await TestData.ConfirmPaymentAsync(callbackSession, second.Token, second.Signature))
            await response.ExpectAsync(HttpStatusCode.OK, "keep a confirmed second payment when refund registration conflicts");

        await AssertRejectedOverpaymentAsync(orderId, second.Token, secondPaymentId, secondAmount, secondCurrency,
            "overpaid:refund-not-registered");
        Assert.Equal(0, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);

        using (var replay = await TestData.ConfirmPaymentAsync(callbackSession, second.Token, second.Signature))
            await replay.ExpectAsync(HttpStatusCode.OK, "replay the callback without financial execution");
        await AssertRejectedOverpaymentAsync(orderId, second.Token, secondPaymentId, secondAmount, secondCurrency,
            "overpaid:refund-not-registered");
        Assert.Equal(0, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);

        var laterKey = $"later-after-rejected-callback-{Guid.NewGuid():N}";
        using var laterRefund = await SendRefundWithMarkerAsync(backOfficeSession, orderId, secondAmount, "Gateway",
            laterKey, $"callback-refund-after-marker-{Guid.NewGuid():N}");
        await laterRefund.ExpectAsync(HttpStatusCode.Conflict,
            "hold a new refund request until the rejected registration is reconciled");
        Assert.Equal("payment.refund_reconciliation_required", await laterRefund.ProblemCodeAsync());
        await AssertNoRefundForKeyAsync(laterKey);
        Assert.Equal(0, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);
        await AssertRejectedRecordListedAsync(secondPaymentId);
    }

    [Fact]
    public async Task Verification_worker_registration_conflict_stops_new_refunds_until_the_payment_is_reconciled()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        var first = await TestData.StartPaymentAsync(customer, orderId, channel);
        var second = await CreateAdditionalAcceptedPaymentAsync(orderId, channel, first.Token);
        await (await TestData.ConfirmPaymentAsync(customer, first.Token, first.Signature))
            .ExpectAsync(HttpStatusCode.OK, "settle the first payment before worker verification");
        Assert.Equal(1, await Sql.StatementAsync(
            "UPDATE [Payments].[PaymentTransactions] SET [CreatedAt] = @createdAt WHERE [Token] = @token AND [Status] = 1",
            ("@createdAt", DateTimeOffset.UtcNow.AddDays(-10)), ("@token", second.Token)));
        var (secondPaymentId, secondAmount, secondCurrency) = await PaymentDetailsAsync(second.Token);

        var (_, _, otherOrderId, _) = await PaidBasketAsync(quantity: 1);
        await SeedRequestedRefundAsync(otherOrderId, 1m, secondCurrency, $"overpay:{second.Token}");

        var control = new RefundConcurrencyControl();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        using var client = factory.CreateClient();
        var admin = new Session(client, _fixture.Admin.AccessToken);
        using (var response = await admin.Client.PostAsync("/api/payments/verify-pending", null))
            await response.ExpectAsync(HttpStatusCode.OK, "run the verification worker against the stale second payment");

        await AssertRejectedOverpaymentAsync(orderId, second.Token, secondPaymentId, secondAmount, secondCurrency,
            "verified:overpaid:refund-not-registered");
        Assert.Equal(0, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);

        using (var replay = await admin.Client.PostAsync("/api/payments/verify-pending", null))
            await replay.ExpectAsync(HttpStatusCode.OK, "rerun verification after the payment is already settled");
        await AssertRejectedOverpaymentAsync(orderId, second.Token, secondPaymentId, secondAmount, secondCurrency,
            "verified:overpaid:refund-not-registered");
        Assert.Equal(0, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);

        var laterKey = $"later-after-rejected-worker-{Guid.NewGuid():N}";
        using var laterRefund = await SendRefundWithMarkerAsync(admin, orderId, secondAmount, "Gateway", laterKey,
            $"worker-refund-after-marker-{Guid.NewGuid():N}");
        await laterRefund.ExpectAsync(HttpStatusCode.Conflict,
            "hold a new refund request until the worker registration is reconciled");
        Assert.Equal("payment.refund_reconciliation_required", await laterRefund.ProblemCodeAsync());
        await AssertNoRefundForKeyAsync(laterKey);
        Assert.Equal(0, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);
        await AssertRejectedRecordListedAsync(secondPaymentId);
    }

    [Fact]
    public async Task Refund_racing_with_payment_and_rejection_marker_commit_cannot_consume_the_second_payment_cap()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        var first = await TestData.StartPaymentAsync(customer, orderId, channel);
        var second = await CreateAdditionalAcceptedPaymentAsync(orderId, channel, first.Token);
        await (await TestData.ConfirmPaymentAsync(customer, first.Token, first.Signature))
            .ExpectAsync(HttpStatusCode.OK, "settle the first payment before the coordinated race");
        var (secondPaymentId, secondAmount, secondCurrency) = await PaymentDetailsAsync(second.Token);
        var firstAmount = await PaidAmountAsync(orderId);
        var requestAmount = firstAmount + secondAmount / 2m;
        Assert.True(requestAmount > firstAmount && requestAmount <= firstAmount + secondAmount,
            "The attempted amount must be affordable only when the second payment is included.");

        const string rejection = "overpaid:refund-not-registered";
        var requestMarker = $"refund-race-{Guid.NewGuid():N}";
        var key = $"refund-race-key-{Guid.NewGuid():N}";
        var control = new RefundConcurrencyControl();
        control.ExpectSecondRequest(requestMarker);
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        using var client = factory.CreateClient();
        var backOffice = new Session(client, _fixture.BackOffice.AccessToken);

        Task<HttpResponseMessage> refundTask;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            await using var transaction = await db.Database.BeginTransactionAsync();
            var lockResource = $"payments.settle.{orderId:N}";
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                DECLARE @result int;
                EXEC @result = sp_getapplock @Resource = {lockResource}, @LockMode = 'Exclusive',
                    @LockOwner = 'Transaction', @LockTimeout = 15000;
                IF @result < 0 THROW 51000, 'Could not acquire coordinated refund race lock.', 1;
                """);

            var secondPayment = await db.Set<PaymentTransaction>().SingleAsync(item => item.Token == second.Token);
            secondPayment.Succeed("coordinated-test-confirmation", DateTimeOffset.UtcNow);
            db.Set<GatewayCallback>().Add(GatewayCallback.Record(second.Token, "confirmed", null, "{}", rejection,
                DateTimeOffset.UtcNow));
            await db.SaveChangesAsync();

            refundTask = SendRefundWithMarkerAsync(backOffice, orderId, requestAmount, "Gateway", key, requestMarker);
            await control.SecondRequestArrived.WaitAsync(TimeSpan.FromSeconds(30));

            // Payment success and its exact token-linked rejection marker become visible together. The request
            // is already in flight while this transaction owns the same order lock as callback and worker.
            await transaction.CommitAsync();
        }

        using var blocked = await refundTask;
        await blocked.ExpectAsync(HttpStatusCode.Conflict,
            "reject the new refund after the second payment and its rejection marker commit");
        Assert.Equal("payment.refund_reconciliation_required", await blocked.ProblemCodeAsync());
        await AssertNoRefundForKeyAsync(key);
        await AssertRejectedOverpaymentAsync(orderId, second.Token, secondPaymentId, secondAmount, secondCurrency,
            rejection);
        Assert.Equal(0, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);
    }

    [Fact]
    public async Task A_healthy_order_still_accepts_a_new_backoffice_refund()
    {
        var (_, _, orderId, _) = await PaidBasketAsync(quantity: 1);
        var amount = await PaidAmountAsync(orderId);
        var key = $"healthy-refund-{Guid.NewGuid():N}";

        using var response = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, amount, currency = "IRR", destination = "Gateway", reason = "سفارش سالم" }, key);

        await response.ExpectAsync(HttpStatusCode.OK, "allow a normal refund when no rejection marker exists");
        var body = await response.JsonAsync();
        Assert.Equal("Succeeded", body.GetProperty("status").GetString());
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        Assert.True(await db.Set<Refund>().AsNoTracking().AnyAsync(item => item.IdempotencyKey == key));
    }

    [Fact]
    public async Task Rejected_payment_registration_marker_keeps_a_new_return_refund_blocked()
    {
        var seeded = await SeedInspectedReturnAsync(hasRejectedPaymentMarker: true);
        Assert.True(seeded.PointsBalance > 0, "The fixture retains a real customer points balance.");
        Assert.Equal(0, await ReturnRestockCountAsync(seeded.ProductId, seeded.ReturnId));
        var control = new RefundConcurrencyControl();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        using var client = factory.CreateClient();
        var backOffice = new Session(client, _fixture.BackOffice.AccessToken);
        var firstKey = $"return-refund-{Guid.NewGuid():N}";

        foreach (var key in new[] { firstKey, firstKey, $"return-refund-new-{Guid.NewGuid():N}" })
        {
            using var response = await SendReturnRefundAsync(backOffice, seeded.ReturnId, key);
            await response.ExpectAsync(HttpStatusCode.Conflict,
                "keep an inspected return pending until Payments confirms the financial result");
            Assert.Equal("return.financial_confirmation_required", await response.ProblemCodeAsync());
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal("نهایی‌کردن مرجوعی تا تأیید نتیجهٔ مالی در دسترس نیست.",
                document.RootElement.GetProperty("detail").GetString());

            var persisted = await ReturnSnapshotAsync(seeded.ReturnId);
            Assert.Equal("Inspected", persisted.Status.ToString());
            Assert.Null(persisted.RefundReference);
            Assert.Null(persisted.RefundedAt);
            Assert.False(await HasPaymentRefundAsync(seeded.OrderId));
            Assert.Equal(0, await ReturnRestockCountAsync(seeded.ProductId, seeded.ReturnId));
            var points = await ReturnClawbackSnapshotAsync(seeded.CustomerId, seeded.ReturnId);
            Assert.Equal(seeded.PointsBalance, points.Balance);
            Assert.Empty(points.Movements);
            Assert.Equal(seeded.LoyaltyMovementCount,
                await ReturnLoyaltyTransactionCountAsync(seeded.CustomerId));
            Assert.Equal(0, control.WalletRefundCalls);
            Assert.Equal(0, control.GatewayRefundCalls);
        }
    }

    [Fact]
    public async Task First_return_finalization_without_payments_evidence_is_read_only()
    {
        var seeded = await SeedInspectedReturnAsync(hasRejectedPaymentMarker: false, approvedAmount: 1_000m);
        var control = new RefundConcurrencyControl();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        using var client = factory.CreateClient();
        var backOffice = new Session(client, _fixture.BackOffice.AccessToken);
        var refundsBefore = await RefundsForOrderAsync(seeded.OrderId);
        var walletMovementsBefore = await WalletSnapshotAsync(seeded.CustomerId);
        var restockBefore = await ReturnRestockCountAsync(seeded.ProductId, seeded.ReturnId);
        var pointsBefore = await ReturnClawbackSnapshotAsync(seeded.CustomerId, seeded.ReturnId);

        using var response = await SendReturnRefundAsync(backOffice, seeded.ReturnId,
            $"finalize-without-evidence-{Guid.NewGuid():N}");

        await response.ExpectAsync(HttpStatusCode.Conflict,
            "the first finalization request without Payments evidence must remain read-only");
        Assert.Equal("return.financial_confirmation_required", await response.ProblemCodeAsync());
        var persisted = await ReturnSnapshotAsync(seeded.ReturnId);
        Assert.Equal("Inspected", persisted.Status.ToString());
        Assert.Null(persisted.RefundReference);
        Assert.Null(persisted.RefundedAt);
        Assert.Equal(refundsBefore.Select(item => item.Id),
            (await RefundsForOrderAsync(seeded.OrderId)).Select(item => item.Id));
        Assert.Equal(walletMovementsBefore, await WalletSnapshotAsync(seeded.CustomerId));
        Assert.Equal(restockBefore, await ReturnRestockCountAsync(seeded.ProductId, seeded.ReturnId));
        var pointsAfter = await ReturnClawbackSnapshotAsync(seeded.CustomerId, seeded.ReturnId);
        Assert.Equal(pointsBefore.Balance, pointsAfter.Balance);
        Assert.Equal(pointsBefore.Movements.Select(item => item.Id), pointsAfter.Movements.Select(item => item.Id));
        Assert.Equal(0, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);
    }

    [Fact]
    public async Task Return_refund_evidence_is_scoped_to_the_return_and_unlinked_manual_refund_is_not_proof()
    {
        var seeded = await SeedInspectedReturnAsync(hasRejectedPaymentMarker: false, approvedAmount: 1_000m);
        var control = new RefundConcurrencyControl();
        control.ReleaseWallet();
        control.ReleaseGateway();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        using var client = factory.CreateClient();
        var backOffice = new Session(client, _fixture.BackOffice.AccessToken);

        using var requested = await SendReturnRefundRequestAsync(backOffice, seeded.ReturnId, $"return-first-{Guid.NewGuid():N}");
        await requested.ExpectAsync(HttpStatusCode.Accepted, "explicitly start the first return refund");
        var initialFinancialResult = Assert.Single(await RefundsForOrderAsync(seeded.OrderId),
            item => item.ReturnRequestId == seeded.ReturnId);
        Assert.Equal(RefundStatus.Succeeded, initialFinancialResult.Status);
        Assert.Equal(1, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);
        var walletMovementsBeforeFinalize = await WalletRefundMovementCountAsync(seeded.CustomerId,
            $"refund:{initialFinancialResult.IdempotencyKey}");
        using var first = await SendReturnRefundAsync(backOffice, seeded.ReturnId, $"return-finalize-first-{Guid.NewGuid():N}");
        await first.ExpectAsync(HttpStatusCode.OK, "complete the first return through its linked Payments refund");
        Assert.Equal(1, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);
        Assert.Equal(walletMovementsBeforeFinalize, await WalletRefundMovementCountAsync(seeded.CustomerId,
            $"refund:{initialFinancialResult.IdempotencyKey}"));
        var firstPersisted = await ReturnSnapshotAsync(seeded.ReturnId);
        Assert.Equal("Refunded", firstPersisted.Status.ToString());
        Assert.StartsWith("payments-refund:", firstPersisted.RefundReference, StringComparison.Ordinal);

        var manualKey = $"manual-same-amount-{Guid.NewGuid():N}";
        using var manual = await backOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId = seeded.OrderId, amount = 1_000m, currency = "IRR", destination = "Gateway", reason = "manual" },
            manualKey);
        await manual.ExpectAsync(HttpStatusCode.OK, "create an unrelated manual refund with the same amount");

        Guid overpaymentId;
        var overpaymentKey = $"overpay-test-{Guid.NewGuid():N}";
        await using (var paymentScope = factory.Services.CreateAsyncScope())
        {
            var paymentContext = paymentScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var firstPayment = await paymentContext.Set<PaymentTransaction>().AsNoTracking()
                .Where(item => item.OrderId == seeded.OrderId && item.Status == PaymentTransactionStatus.Succeeded)
                .SingleAsync();
            var syntheticOverpayment = PaymentTransaction.Create(seeded.OrderId, firstPayment.ChannelId,
                1_000m, "IRR", $"overpayment-{Guid.NewGuid():N}", DateTimeOffset.UtcNow);
            syntheticOverpayment.Succeed("test-overpayment", DateTimeOffset.UtcNow);
            var seededOverpaymentRefund = Refund.Request(seeded.OrderId, syntheticOverpayment.Id.Value, 1_000m,
                "IRR", RefundDestination.Wallet, "تسویهٔ بازپرداخت اضافه‌پرداخت آزمایشی",
                overpaymentKey, DateTimeOffset.UtcNow, seeded.CustomerId,
                RefundDestination.Wallet);
            seededOverpaymentRefund.CompleteWalletCredit("test-overpayment-wallet", DateTimeOffset.UtcNow);
            paymentContext.Set<PaymentTransaction>().Add(syntheticOverpayment);
            paymentContext.Set<Refund>().Add(seededOverpaymentRefund);
            await paymentContext.SaveChangesAsync();
            overpaymentId = syntheticOverpayment.Id.Value;
        }
        var overpaymentRefund = Assert.Single(await RefundsForOrderAsync(seeded.OrderId),
            item => item.PaymentTransactionId == overpaymentId);
        Assert.Equal(RefundStatus.Succeeded, overpaymentRefund.Status);
        Assert.Equal(1_000m, overpaymentRefund.Amount);
        Assert.Null(overpaymentRefund.ReturnRequestId);

        var secondReturnId = await SeedInspectedReturnForOrderAsync(seeded.OrderId, seeded.CustomerId,
            seeded.ProductId, seeded.PaidLineTotal, destination: OnlineShop.Services.Returns.Domain.ReturnRequests.Enumerations.RefundDestination.OriginalGateway,
            approvedAmount: 1_000m);
        var secondReturn = await ReturnSnapshotAsync(secondReturnId);
        Assert.Equal(seeded.OrderId, secondReturn.OrderId);
        Assert.Equal((await ReturnSnapshotAsync(seeded.ReturnId)).TotalRefund, secondReturn.TotalRefund);
        await using (var readerScope = factory.Services.CreateAsyncScope())
        {
            var reader = readerScope.ServiceProvider.GetRequiredService<IReturnRefundEvidenceReader>();
            Assert.Null(await reader.FindAsync(secondReturnId));
        }
        control.MakeGatewayOutcomeUnknown();

        using var secondRequest = await SendReturnRefundRequestAsync(backOffice, secondReturnId, $"return-second-{Guid.NewGuid():N}");
        await secondRequest.ExpectAsync(HttpStatusCode.Accepted, "explicitly start the second return refund");
        using var second = await SendReturnRefundAsync(backOffice, secondReturnId, $"return-finalize-second-{Guid.NewGuid():N}");
        await second.ExpectAsync(HttpStatusCode.Conflict,
            "an unrelated same-amount manual refund must not finalize the second return");
        Assert.Equal("return.financial_confirmation_required", await second.ProblemCodeAsync());

        var payments = await RefundsForOrderAsync(seeded.OrderId);
        var linkedFirst = Assert.Single(payments, item => item.ReturnRequestId == seeded.ReturnId);
        Assert.Equal(RefundStatus.Succeeded, linkedFirst.Status);
        var linkedSecond = Assert.Single(payments, item => item.ReturnRequestId == secondReturnId);
        Assert.Equal(RefundStatus.Requested, linkedSecond.Status);
        var unlinkedManual = Assert.Single(payments, item => item.IdempotencyKey == manualKey);
        Assert.Null(unlinkedManual.ReturnRequestId);
        var unlinkedOverpayment = Assert.Single(payments, item => item.IdempotencyKey == overpaymentKey);
        Assert.Equal(overpaymentId, unlinkedOverpayment.PaymentTransactionId);
        Assert.Equal(1_000m, unlinkedOverpayment.Amount);
        Assert.Null(unlinkedOverpayment.ReturnRequestId);
        Assert.Equal("Inspected", (await ReturnSnapshotAsync(secondReturnId)).Status.ToString());
        Assert.Equal(1, control.WalletRefundCalls);
        Assert.Equal(2, control.GatewayRefundCalls);
    }

    [Fact]
    public async Task Concurrent_return_requests_with_different_keys_create_one_linked_refund_and_one_wallet_effect()
    {
        var seeded = await SeedInspectedReturnAsync(hasRejectedPaymentMarker: false, approvedAmount: 1_000m);
        var control = new RefundConcurrencyControl();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        using var client = factory.CreateClient();
        var backOffice = new Session(client, _fixture.BackOffice.AccessToken);
        var firstKey = $"return-race-a-{Guid.NewGuid():N}";
        var secondKey = $"return-race-b-{Guid.NewGuid():N}";
        control.ExpectSecondRequest("second-return-request");

        var firstTask = SendReturnRefundRequestAsync(backOffice, seeded.ReturnId, firstKey);
        await control.WalletEntered.WaitAsync(TimeSpan.FromSeconds(30));
        var secondTask = SendReturnRefundRequestAsync(backOffice, seeded.ReturnId, secondKey, "second-return-request");
        try
        {
            await control.SecondRequestArrived.WaitAsync(TimeSpan.FromSeconds(30));
        }
        finally
        {
            control.ReleaseWallet();
        }

        using var first = await firstTask;
        using var second = await secondTask;
        Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, second.StatusCode);

        var linked = Assert.Single(await RefundsForOrderAsync(seeded.OrderId),
            item => item.ReturnRequestId == seeded.ReturnId);
        Assert.Equal(RefundStatus.Succeeded, linked.Status);
        Assert.Equal(1, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);
        Assert.Equal(1L, await WalletRefundMovementCountAsync(seeded.CustomerId, $"refund:{linked.IdempotencyKey}"));
        using var finalized = await SendReturnRefundAsync(backOffice, seeded.ReturnId,
            $"return-race-finalize-{Guid.NewGuid():N}");
        await finalized.ExpectAsync(HttpStatusCode.OK, "finalize only after linked Payments evidence is durable");
        Assert.Equal("Refunded", (await ReturnSnapshotAsync(seeded.ReturnId)).Status.ToString());
    }

    [Fact]
    public async Task Concurrent_return_finalization_returns_conflict_for_stale_writer_and_read_only_replay()
    {
        var seeded = await SeedInspectedReturnAsync(hasRejectedPaymentMarker: false, approvedAmount: 1_000m);
        var control = new RefundConcurrencyControl();
        control.ReleaseWallet();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        using var client = factory.CreateClient();
        var backOffice = new Session(client, _fixture.BackOffice.AccessToken);
        var requestKey = $"return-finalize-race-request-{Guid.NewGuid():N}";
        using var requestRefund = await SendReturnRefundRequestAsync(backOffice, seeded.ReturnId, requestKey);
        await requestRefund.ExpectAsync(HttpStatusCode.Accepted, "complete the refund before return finalization");
        var evidence = await ReturnRefundEvidenceAsync(factory, seeded.ReturnId);
        var barrierReader = new ConcurrentReturnRefundEvidenceReader(evidence!, expectedReaders: 2);
        using var coordinatedFactory = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IReturnRefundEvidenceReader>();
                services.AddSingleton<IReturnRefundEvidenceReader>(barrierReader);
            }));
        using var coordinatedClient = coordinatedFactory.CreateClient();
        var coordinatedBackOffice = new Session(coordinatedClient, _fixture.BackOffice.AccessToken);

        var firstTask = SendReturnRefundAsync(coordinatedBackOffice, seeded.ReturnId,
            $"return-finalize-race-a-{Guid.NewGuid():N}");
        var secondTask = SendReturnRefundAsync(coordinatedBackOffice, seeded.ReturnId,
            $"return-finalize-race-b-{Guid.NewGuid():N}");
        await barrierReader.BothReadsStarted.WaitAsync(TimeSpan.FromSeconds(30));
        barrierReader.Release();
        using var first = await firstTask;
        using var second = await secondTask;

        Assert.Equal(1, new[] { first.StatusCode, second.StatusCode }.Count(status => status == HttpStatusCode.OK));
        var conflict = Assert.Single(new[] { first, second }, response => response.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal("request.concurrency_conflict", await conflict.ProblemCodeAsync());
        Assert.DoesNotContain(new[] { first.StatusCode, second.StatusCode },
            status => status == HttpStatusCode.InternalServerError);
        Assert.Equal("Refunded", (await ReturnSnapshotAsync(seeded.ReturnId)).Status.ToString());
        Assert.Equal(1, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);
        Assert.Equal(1L, await WalletRefundMovementCountAsync(seeded.CustomerId, $"refund:{requestKey}"));

        using var replay = await SendReturnRefundAsync(coordinatedBackOffice, seeded.ReturnId,
            $"return-finalize-race-replay-{Guid.NewGuid():N}");
        await replay.ExpectAsync(HttpStatusCode.OK, "a later replay of a finalized return must remain read-only");
        Assert.Equal("Refunded", (await ReturnSnapshotAsync(seeded.ReturnId)).Status.ToString());
        Assert.Equal(1, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);
        Assert.Equal(1L, await WalletRefundMovementCountAsync(seeded.CustomerId, $"refund:{requestKey}"));
    }

    [Fact]
    public async Task Changed_approved_return_facts_conflict_with_existing_link_without_another_financial_call()
    {
        var seeded = await SeedInspectedReturnAsync(hasRejectedPaymentMarker: false, approvedAmount: 1_000m);
        var control = new RefundConcurrencyControl();
        control.ReleaseWallet();
        control.MakeWalletOutcomeUnknown();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        using var client = factory.CreateClient();
        var backOffice = new Session(client, _fixture.BackOffice.AccessToken);

        using var initial = await SendReturnRefundRequestAsync(backOffice, seeded.ReturnId, $"return-mismatch-a-{Guid.NewGuid():N}");
        await initial.ExpectAsync(HttpStatusCode.Accepted, "leave an unknown linked request pending");
        Assert.Equal("Requested", (await initial.JsonAsync()).GetProperty("status").GetString());
        var original = Assert.Single(await RefundsForOrderAsync(seeded.OrderId),
            item => item.ReturnRequestId == seeded.ReturnId);
        Assert.Equal(RefundStatus.Requested, original.Status);

        Assert.Equal(1, await Sql.StatementAsync(
            "UPDATE [ReturnRequests] SET [RefundAmount] = @amount WHERE [Id] = @return",
            ("@amount", 1_001m), ("@return", seeded.ReturnId)));
        using var changed = await SendReturnRefundRequestAsync(backOffice, seeded.ReturnId,
            $"return-mismatch-b-{Guid.NewGuid():N}");
        await changed.ExpectAsync(HttpStatusCode.Conflict,
            "a new idempotency key cannot replace the approved facts linked to the existing refund");
        Assert.Equal("idempotency.key_reused", await changed.ProblemCodeAsync());

        var stillOriginal = Assert.Single(await RefundsForOrderAsync(seeded.OrderId),
            item => item.ReturnRequestId == seeded.ReturnId);
        Assert.Equal(original.Id, stillOriginal.Id);
        Assert.Equal(1_000m, stillOriginal.Amount);
        Assert.Equal(RefundStatus.Requested, stillOriginal.Status);
        Assert.Equal("Inspected", (await ReturnSnapshotAsync(seeded.ReturnId)).Status.ToString());
        Assert.Equal(1, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);
    }

    [Fact]
    public async Task Return_retry_after_payments_commit_recovers_persisted_success_without_a_second_financial_call()
    {
        var seeded = await SeedInspectedReturnAsync(hasRejectedPaymentMarker: false, approvedAmount: 1_000m);
        var control = new RefundConcurrencyControl();
        control.ReleaseWallet();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        using var client = factory.CreateClient();
        var backOffice = new Session(client, _fixture.BackOffice.AccessToken);
        using var requestResponse = await SendReturnRefundRequestAsync(backOffice, seeded.ReturnId,
            $"return-cut-start-{Guid.NewGuid():N}");
        await requestResponse.ExpectAsync(HttpStatusCode.Accepted, "start the financial request explicitly");
        var trigger = $"RejectReturnFinalization_{Guid.NewGuid():N}";
        await Sql.StatementAsync($"""
            CREATE TRIGGER [dbo].[{trigger}]
            ON [ReturnRequests]
            AFTER UPDATE
            AS
            BEGIN
                IF EXISTS (SELECT 1 FROM inserted WHERE [Id] = '{seeded.ReturnId:D}' AND [Status] = 5)
                BEGIN
                    ;THROW 51130, 'Simulated Returns finalization commit failure.', 1;
                END
            END
            """);

        try
        {
            using var failedFinalize = await SendReturnRefundAsync(backOffice, seeded.ReturnId,
                $"return-cut-{Guid.NewGuid():N}");
            Assert.Equal(HttpStatusCode.InternalServerError, failedFinalize.StatusCode);
        }
        finally
        {
            await Sql.StatementAsync($"DROP TRIGGER [dbo].[{trigger}]");
        }

        var paymentResult = Assert.Single(await RefundsForOrderAsync(seeded.OrderId),
            item => item.ReturnRequestId == seeded.ReturnId);
        Assert.Equal(RefundStatus.Succeeded, paymentResult.Status);
        Assert.Equal("Inspected", (await ReturnSnapshotAsync(seeded.ReturnId)).Status.ToString());
        Assert.Equal(1, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);
        var walletCountBeforeReplay = await WalletRefundMovementCountAsync(seeded.CustomerId,
            $"refund:{paymentResult.IdempotencyKey}");

        using var replay = await SendReturnRefundAsync(backOffice, seeded.ReturnId,
            $"return-recovery-{Guid.NewGuid():N}");
        await replay.ExpectAsync(HttpStatusCode.OK, "finalize from the already-persisted Payments result");

        var recovered = await ReturnSnapshotAsync(seeded.ReturnId);
        Assert.Equal("Refunded", recovered.Status.ToString());
        Assert.Equal($"payments-refund:{paymentResult.Id.Value:N}", recovered.RefundReference);
        Assert.Equal(1, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);
        Assert.Equal(walletCountBeforeReplay, await WalletRefundMovementCountAsync(seeded.CustomerId,
            $"refund:{paymentResult.IdempotencyKey}"));
        Assert.Equal(0, await ReturnRestockCountAsync(seeded.ProductId, seeded.ReturnId));
        var points = await ReturnClawbackSnapshotAsync(seeded.CustomerId, seeded.ReturnId);
        Assert.Equal(seeded.PointsBalance, points.Balance);
        Assert.Empty(points.Movements);
        Assert.Equal(seeded.LoyaltyMovementCount, await ReturnLoyaltyTransactionCountAsync(seeded.CustomerId));
    }

    [Fact]
    public async Task Finalization_does_not_repeat_wallet_credit_or_upgrade_requested_payments_result()
    {
        var seeded = await SeedInspectedReturnAsync(hasRejectedPaymentMarker: false, approvedAmount: 1_000m);
        var control = new RefundConcurrencyControl();
        control.ReleaseWallet();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        using var client = factory.CreateClient();
        var backOffice = new Session(client, _fixture.BackOffice.AccessToken);
        var key = $"return-wallet-commit-gap-{Guid.NewGuid():N}";
        var trigger = $"RejectReturnRefundCompletion_{Guid.NewGuid():N}";
        await Sql.StatementAsync($"""
            CREATE TRIGGER [Payments].[{trigger}]
            ON [Payments].[Refunds]
            AFTER UPDATE
            AS
            BEGIN
                IF EXISTS (SELECT 1 FROM inserted WHERE [IdempotencyKey] = N'{key}' AND [Status] = 2)
                BEGIN
                    ;THROW 51132, 'Simulated Payments result persistence failure after wallet commit.', 1;
                END
            END
            """);

        try
        {
            using var started = await SendReturnRefundRequestAsync(backOffice, seeded.ReturnId, key);
            Assert.Equal(HttpStatusCode.InternalServerError, started.StatusCode);
        }
        finally
        {
            await Sql.StatementAsync($"DROP TRIGGER [Payments].[{trigger}]");
        }

        var linked = Assert.Single(await RefundsForOrderAsync(seeded.OrderId),
            item => item.ReturnRequestId == seeded.ReturnId);
        Assert.Equal(RefundStatus.Requested, linked.Status);
        Assert.Null(linked.CompletedAt);
        var walletCount = await WalletRefundMovementCountAsync(seeded.CustomerId, $"refund:{key}");
        Assert.Equal(1, walletCount);
        Assert.Equal(1, control.WalletRefundCalls);

        using var finalize = await SendReturnRefundAsync(backOffice, seeded.ReturnId,
            $"return-finalize-wallet-gap-{Guid.NewGuid():N}");
        await finalize.ExpectAsync(HttpStatusCode.Conflict,
            "a committed wallet credit without successful Payments evidence cannot finalize or be repeated");
        Assert.Equal("return.financial_confirmation_required", await finalize.ProblemCodeAsync());

        var afterFinalize = Assert.Single(await RefundsForOrderAsync(seeded.OrderId),
            item => item.ReturnRequestId == seeded.ReturnId);
        Assert.Equal(linked.Id, afterFinalize.Id);
        Assert.Equal(RefundStatus.Requested, afterFinalize.Status);
        Assert.Equal(walletCount, await WalletRefundMovementCountAsync(seeded.CustomerId, $"refund:{key}"));
        Assert.Equal("Inspected", (await ReturnSnapshotAsync(seeded.ReturnId)).Status.ToString());
        Assert.Equal(1, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);
    }

    [Fact]
    public async Task Return_request_replay_applies_committed_wallet_evidence_without_a_second_credit()
    {
        var seeded = await SeedInspectedReturnAsync(hasRejectedPaymentMarker: false, approvedAmount: 1_000m);
        await SetWalletCurrencyAsync(seeded.CustomerId, "TOM");
        var control = new RefundConcurrencyControl();
        control.ReleaseWallet();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        using var client = factory.CreateClient();
        var backOffice = new Session(client, _fixture.BackOffice.AccessToken);
        var key = $"return-wallet-recover-{Guid.NewGuid():N}";
        var trigger = $"RejectReturnRefundCompletion_{Guid.NewGuid():N}";
        await Sql.StatementAsync($"""
            CREATE TRIGGER [Payments].[{trigger}]
            ON [Payments].[Refunds]
            AFTER UPDATE
            AS
            BEGIN
                IF EXISTS (SELECT 1 FROM inserted WHERE [IdempotencyKey] = N'{key}' AND [Status] = 2)
                BEGIN
                    ;THROW 51132, 'Simulated Payments result persistence failure after wallet commit.', 1;
                END
            END
            """);

        try
        {
            using var failed = await SendReturnRefundRequestAsync(backOffice, seeded.ReturnId, key);
            Assert.Equal(HttpStatusCode.InternalServerError, failed.StatusCode);
        }
        finally
        {
            await Sql.StatementAsync($"DROP TRIGGER [Payments].[{trigger}]");
        }

        var pending = Assert.Single(await RefundsForOrderAsync(seeded.OrderId),
            item => item.ReturnRequestId == seeded.ReturnId);
        Assert.Equal(RefundStatus.Requested, pending.Status);
        Assert.Equal("Inspected", (await ReturnSnapshotAsync(seeded.ReturnId)).Status.ToString());
        Assert.Equal(1L, await WalletRefundMovementCountAsync(seeded.CustomerId, $"refund:{key}"));
        var committedCredit = await WalletMovementAsync($"refund:{key}");
        Assert.Equal(100m, committedCredit.Amount);
        Assert.Equal("TOM", committedCredit.Currency);
        Assert.Equal(1, control.WalletRefundCalls);

        using var replay = await SendReturnRefundRequestAsync(backOffice, seeded.ReturnId, key);
        await replay.ExpectAsync(HttpStatusCode.Accepted, "recover the committed wallet evidence on request replay");
        Assert.Equal("Succeeded", (await replay.JsonAsync()).GetProperty("status").GetString());
        var recovered = Assert.Single(await RefundsForOrderAsync(seeded.OrderId),
            item => item.ReturnRequestId == seeded.ReturnId);
        Assert.Equal(RefundStatus.Succeeded, recovered.Status);
        Assert.Equal(1, control.WalletRefundCalls);
        Assert.Equal(1L, await WalletRefundMovementCountAsync(seeded.CustomerId, $"refund:{key}"));

        using var finalize = await SendReturnRefundAsync(backOffice, seeded.ReturnId,
            $"return-wallet-recover-finalize-{Guid.NewGuid():N}");
        await finalize.ExpectAsync(HttpStatusCode.OK, "finalize the return from recovered Payments evidence");
        Assert.Equal("Refunded", (await ReturnSnapshotAsync(seeded.ReturnId)).Status.ToString());
        Assert.Equal(1, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);
        Assert.Equal(1L, await WalletRefundMovementCountAsync(seeded.CustomerId, $"refund:{key}"));
    }

    [Theory]
    [InlineData("owner")]
    [InlineData("amount")]
    public async Task Return_request_replay_rejects_conflicting_wallet_evidence_with_warning(string mismatch)
    {
        var seeded = await SeedInspectedReturnAsync(hasRejectedPaymentMarker: false, approvedAmount: 1_000m);
        var control = new RefundConcurrencyControl();
        control.ReleaseWallet();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        using var loggerProvider = new CapturingLoggerProvider();
        using var loggingFactory = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ILoggerFactory>();
                services.AddSingleton<ILoggerFactory>(new CapturingLoggerFactory(loggerProvider));
            }));
        using var client = loggingFactory.CreateClient();
        var backOffice = new Session(client, _fixture.BackOffice.AccessToken);
        var key = $"return-wallet-conflict-{Guid.NewGuid():N}";
        var trigger = $"RejectReturnRefundCompletion_{Guid.NewGuid():N}";
        await Sql.StatementAsync($"""
            CREATE TRIGGER [Payments].[{trigger}]
            ON [Payments].[Refunds]
            AFTER UPDATE
            AS
            BEGIN
                IF EXISTS (SELECT 1 FROM inserted WHERE [IdempotencyKey] = N'{key}' AND [Status] = 2)
                BEGIN
                    ;THROW 51132, 'Simulated Payments result persistence failure after wallet commit.', 1;
                END
            END
            """);

        try
        {
            using var failed = await SendReturnRefundRequestAsync(backOffice, seeded.ReturnId, key);
            Assert.Equal(HttpStatusCode.InternalServerError, failed.StatusCode);
        }
        finally
        {
            await Sql.StatementAsync($"DROP TRIGGER [Payments].[{trigger}]");
        }

        var pending = Assert.Single(await RefundsForOrderAsync(seeded.OrderId),
            item => item.ReturnRequestId == seeded.ReturnId);
        Assert.Equal(RefundStatus.Requested, pending.Status);
        Guid evidenceOwner;
        decimal evidenceAmount;
        if (mismatch == "owner")
        {
            var otherCustomer = await TestData.RegisterCustomerAsync(_fixture);
            evidenceOwner = await CustomerIdAsync(otherCustomer);
            evidenceAmount = pending.Amount;
            Assert.Equal(1, await Sql.StatementAsync(
                "UPDATE [Loyalty].[WalletTransactions] SET [UserId] = @owner WHERE [PaymentRefundId] = @refund",
                ("@owner", evidenceOwner), ("@refund", pending.Id.Value)));
        }
        else
        {
            evidenceOwner = seeded.CustomerId;
            evidenceAmount = pending.Amount + 1m;
            Assert.Equal(1, await Sql.StatementAsync(
                "UPDATE [Loyalty].[WalletTransactions] SET [PaymentRefundAmount] = @amount WHERE [PaymentRefundId] = @refund",
                ("@amount", evidenceAmount), ("@refund", pending.Id.Value)));
        }

        using var replay = await SendReturnRefundRequestAsync(backOffice, seeded.ReturnId, key);
        await replay.ExpectAsync(HttpStatusCode.Accepted, "leave conflicting wallet evidence pending");
        Assert.Equal("Requested", (await replay.JsonAsync()).GetProperty("status").GetString());
        Assert.Equal(RefundStatus.Requested,
            Assert.Single(await RefundsForOrderAsync(seeded.OrderId), item => item.Id == pending.Id).Status);
        Assert.Equal("Inspected", (await ReturnSnapshotAsync(seeded.ReturnId)).Status.ToString());
        Assert.Equal(1, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);
        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Loyalty].[WalletTransactions] WHERE [PaymentRefundId] = @refund",
            ("@refund", pending.Id.Value)));

        var warning = Assert.Single(loggerProvider.Entries, entry =>
            entry.Level == LogLevel.Warning
            && entry.Properties.TryGetValue("SettlementGap", out var value)
            && Equals(value, "RefundWalletEvidenceConflict"));
        Assert.Equal(pending.Id.Value, warning.Properties["PaymentRefundId"]);
        Assert.Equal(seeded.OrderId, warning.Properties["OrderId"]);
        Assert.Equal(pending.PaymentTransactionId, warning.Properties["PaymentTransactionId"]);
        Assert.Equal(seeded.CustomerId, warning.Properties["ExpectedOwnerId"]);
        Assert.Equal(evidenceOwner, warning.Properties["EvidenceOwnerId"]);
        Assert.Equal(pending.Amount, warning.Properties["ExpectedAmount"]);
        Assert.Equal(evidenceAmount, warning.Properties["EvidenceSourceAmount"]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Gateway_decline_or_unknown_does_not_fallback_to_wallet_or_finalize_return(bool declined)
    {
        var seeded = await SeedInspectedReturnAsync(hasRejectedPaymentMarker: false,
            destination: OnlineShop.Services.Returns.Domain.ReturnRequests.Enumerations.RefundDestination.OriginalGateway,
            approvedAmount: 1_000m);
        var control = new RefundConcurrencyControl();
        control.ReleaseGateway();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        using var client = factory.CreateClient();
        var backOffice = new Session(client, _fixture.BackOffice.AccessToken);
        if (declined) control.MakeGatewayOutcomeDeclined(); else control.MakeGatewayOutcomeUnknown();

        using var request = await SendReturnRefundRequestAsync(backOffice, seeded.ReturnId,
            $"return-gateway-{Guid.NewGuid():N}");
        await request.ExpectAsync(HttpStatusCode.Accepted, "record the explicit gateway refund request");
        using var response = await SendReturnRefundAsync(backOffice, seeded.ReturnId,
            $"return-gateway-finalize-{Guid.NewGuid():N}");
        await response.ExpectAsync(HttpStatusCode.Conflict, "only persisted success for the approved gateway destination can finalize");
        Assert.Equal("return.financial_confirmation_required", await response.ProblemCodeAsync());
        var linked = Assert.Single(await RefundsForOrderAsync(seeded.OrderId),
            item => item.ReturnRequestId == seeded.ReturnId);
        Assert.Equal(RefundStatus.Requested, linked.Status);
        Assert.Equal(OnlineShop.Services.Payments.Domain.Refunds.Enumerations.RefundDestination.Gateway,
            linked.Destination);
        Assert.Equal(0, control.WalletRefundCalls);
        Assert.Equal(1, control.GatewayRefundCalls);
        Assert.Equal("Inspected", (await ReturnSnapshotAsync(seeded.ReturnId)).Status.ToString());
    }

    [Fact]
    public async Task Historical_refunded_return_replay_is_read_only_and_does_not_claim_new_payment_confirmation()
    {
        var seeded = await SeedInspectedReturnAsync(hasRejectedPaymentMarker: false);
        const string historicalReference = "wallet:historical-return-reference";
        await using (var scope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var returns = scope.ServiceProvider.GetRequiredService<ReturnsDbContext>();
            var request = await returns.Set<ReturnRequest>().SingleAsync(item =>
                item.Id == OnlineShop.Services.Returns.Domain.ReturnRequests.StronglyTypeds.ReturnRequestId.From(seeded.ReturnId));
            request.MarkRefunded(historicalReference);
            await returns.SaveChangesAsync();
        }
        var historicalRefundedAt = (await ReturnSnapshotAsync(seeded.ReturnId)).RefundedAt;
        Assert.NotNull(historicalRefundedAt);

        var control = new RefundConcurrencyControl();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        using var client = factory.CreateClient();
        var backOffice = new Session(client, _fixture.BackOffice.AccessToken);
        using var replay = await SendReturnRefundAsync(backOffice, seeded.ReturnId, $"historical-{Guid.NewGuid():N}");

        await replay.ExpectAsync(HttpStatusCode.OK, "return the stored historical return result read-only");
        using var responseBody = JsonDocument.Parse(await replay.Content.ReadAsStringAsync());
        Assert.Equal("Refunded", responseBody.RootElement.GetProperty("status").GetString());
        Assert.Equal(historicalReference, responseBody.RootElement.GetProperty("refundReference").GetString());

        var persisted = await ReturnSnapshotAsync(seeded.ReturnId);
        Assert.Equal("Refunded", persisted.Status.ToString());
        Assert.Equal(historicalReference, persisted.RefundReference);
        Assert.Equal(historicalRefundedAt, persisted.RefundedAt);
        Assert.False(await HasPaymentRefundAsync(seeded.OrderId));
        Assert.Equal(0, await ReturnRestockCountAsync(seeded.ProductId, seeded.ReturnId));
        var points = await ReturnClawbackSnapshotAsync(seeded.CustomerId, seeded.ReturnId);
        Assert.Equal(seeded.PointsBalance, points.Balance);
        Assert.Empty(points.Movements);
        Assert.Equal(seeded.LoyaltyMovementCount, await ReturnLoyaltyTransactionCountAsync(seeded.CustomerId));
        Assert.Equal(0, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);
    }

    [Fact]
    public async Task Rejected_overpayment_view_is_authorized_read_only_deduplicated_and_pages_old_transactions()
    {
        var (_, _, orderId, channel) = await PaidBasketAsync(quantity: 1);
        var baseTime = DateTimeOffset.UtcNow.AddYears(1);
        var transactionIds = new List<Guid>();
        var staleTransactionId = Guid.Empty;
        await using (var scope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            for (var index = 0; index < 21; index++)
            {
                var token = $"rejected-view-{Guid.NewGuid():N}";
                var createdAt = index == 20 ? new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.Zero) : baseTime.AddMinutes(index);
                var payment = PaymentTransaction.Create(orderId, new PaymentChannelId(channel), 1m, "IRR", token, createdAt);
                payment.Succeed("test-reference", createdAt);
                db.Set<PaymentTransaction>().Add(payment);
                var outcome = index % 2 == 0
                    ? "overpaid:refund-not-registered"
                    : "verified:overpaid:refund-not-registered";
                db.Set<GatewayCallback>().Add(GatewayCallback.Record(token, "verified", "must-not-be-returned",
                    "must-not-be-returned", outcome, createdAt));
                if (index == 0)
                    db.Set<GatewayCallback>().Add(GatewayCallback.Record(token, "verified", "secret", "secret",
                        outcome, createdAt.AddSeconds(1)));
                transactionIds.Add(payment.Id.Value);
                if (index == 20) staleTransactionId = payment.Id.Value;
            }
            await db.SaveChangesAsync();
        }

        var before = await FinancialAndAuditCountsAsync();
        using (var anonymous = await _fixture.Anonymous.Client.GetAsync("/api/payments/refund-registration-rejections"))
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        using (var wrongRole = await _fixture.Customer.Client.GetAsync("/api/payments/refund-registration-rejections"))
            Assert.Equal(HttpStatusCode.Forbidden, wrongRole.StatusCode);

        var found = new List<JsonElement>();
        int totalPages;
        using (var firstPage = await _fixture.BackOffice.Client.GetAsync(
                   "/api/payments/refund-registration-rejections?page=1&pageSize=20"))
        {
            await firstPage.ExpectAsync(HttpStatusCode.OK, "read the first authorized rejection page");
            var firstBody = await firstPage.JsonAsync();
            totalPages = firstBody.GetProperty("totalPages").GetInt32();
            found.AddRange(firstBody.GetProperty("items").EnumerateArray().Select(item => item.Clone()));
            Assert.DoesNotContain(found, item => item.GetProperty("paymentTransactionId").GetGuid() == staleTransactionId);
        }
        for (var page = 2; page <= totalPages; page++)
        {
            using var response = await _fixture.BackOffice.Client.GetAsync(
                $"/api/payments/refund-registration-rejections?page={page}&pageSize=20");
            await response.ExpectAsync(HttpStatusCode.OK, $"read rejection page {page}");
            found.AddRange((await response.JsonAsync()).GetProperty("items").EnumerateArray().Select(item => item.Clone()));
        }

        var returnedIds = found.Select(item => item.GetProperty("paymentTransactionId").GetGuid()).ToArray();
        Assert.Equal(returnedIds.Length, returnedIds.Distinct().Count());
        Assert.All(transactionIds, id => Assert.Contains(id, returnedIds));
        var stale = Assert.Single(found, item => item.GetProperty("paymentTransactionId").GetGuid() == staleTransactionId);
        Assert.Equal(orderId, stale.GetProperty("orderId").GetGuid());
        Assert.Equal(1m, stale.GetProperty("amount").GetDecimal());
        Assert.Equal("IRR", stale.GetProperty("currency").GetString());
        Assert.Equal("overpaid:refund-not-registered", stale.GetProperty("recordedReason").GetString());
        foreach (var item in found)
        {
            Assert.False(item.TryGetProperty("token", out _));
            Assert.False(item.TryGetProperty("signature", out _));
            Assert.False(item.TryGetProperty("rawBody", out _));
            Assert.True(item.TryGetProperty("occurredAt", out _));
        }

        Assert.Equal(before, await FinancialAndAuditCountsAsync());
    }

    [Fact]
    public async Task A_second_payment_for_the_same_order_is_refunded_to_the_wallet()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);

        var first = await TestData.StartPaymentAsync(customer, orderId, channel);
        // The buyer double-clicks: the storefront opens a second payment before the first callback lands.
        var second = await CreateAdditionalAcceptedPaymentAsync(orderId, channel, first.Token);

        await (await TestData.ConfirmPaymentAsync(customer, first.Token, first.Signature))
            .ExpectAsync(HttpStatusCode.OK, "settle the first payment");
        var overpaid = await TestData.ConfirmPaymentAsync(customer, second.Token, second.Signature);
        await overpaid.ExpectAsync(HttpStatusCode.OK, "settle the second payment");

        // A successful Payments refund row alone does not prove wallet credit; assert the Loyalty ledger too.
        var refunds = await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[Refunds] WHERE [OrderId] = @order AND [Status] = 2",
            ("@order", orderId));
        Assert.Equal(1L, refunds);
        var refunded = await Sql.ScalarAsync(
            "SELECT COALESCE(SUM([Amount]), 0) FROM [Payments].[Refunds] WHERE [OrderId] = @order AND [IdempotencyKey] = @refundKey AND [Status] = 2",
            ("@order", orderId), ("@refundKey", $"overpay:{second.Token}"));
        var secondPaymentAmount = await Sql.ScalarAsync(
            "SELECT COALESCE(SUM([Amount]), 0) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order AND [Token] = @token AND [Status] = 2",
            ("@order", orderId), ("@token", second.Token));
        string refundCurrency;
        string walletCurrency;
        await using (var verifyScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var payments = verifyScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            refundCurrency = await payments.Set<Refund>().AsNoTracking()
                .Where(item => item.OrderId == orderId && item.IdempotencyKey == $"overpay:{second.Token}")
                .Select(item => item.Currency).SingleAsync();
            var loyalty = verifyScope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
            var ownerId = await CustomerIdAsync(customer);
            walletCurrency = await loyalty.Set<WalletAccount>().AsNoTracking()
                .Where(item => item.UserId == ownerId).Select(item => item.Currency).SingleAsync();
        }
        var expectedWalletAmount = (refundCurrency, walletCurrency) switch
        {
            ("IRR", "TOM") => secondPaymentAmount / 10m,
            ("TOM", "IRR") => secondPaymentAmount * 10m,
            _ => secondPaymentAmount
        };
        var creditedWalletMovements = await Sql.CountAsync(
            """
            SELECT COUNT(*) FROM [Loyalty].[WalletTransactions] wallet
            INNER JOIN [Orders].[Orders] orders ON orders.[CustomerId] = wallet.[UserId]
            WHERE orders.[Id] = @order
              AND wallet.[IdempotencyKey] = @walletKey
              AND wallet.[Amount] = @refundAmount
            """,
            ("@order", orderId),
            ("@walletKey", $"refund:overpay:{second.Token}"),
            ("@refundAmount", expectedWalletAmount));
        Assert.True(secondPaymentAmount > 0, "the second payment must be settled for this order");
        Assert.Equal(secondPaymentAmount, refunded);
        Assert.Equal(1L, creditedWalletMovements);
        Assert.Equal("IRR", refundCurrency);
    }

    [Fact]
    public async Task Direct_wallet_refund_is_committed_before_the_first_credit_and_replay_is_read_only()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var amount = await PaidAmountAsync(orderId);
        var paymentCurrency = await CurrencyForLatestPaidPaymentAsync(orderId);
        var key = $"intent-before-wallet-{Guid.NewGuid():N}";
        var control = new RefundConcurrencyControl();
        using var factory = new RefundConcurrencyApiFactory(control);
        using var client = factory.CreateClient();
        var backOffice = new Session(client, _fixture.BackOffice.AccessToken);

        try
        {
            var firstTask = backOffice.PostJsonAsync("/api/payments/refunds",
                new { orderId, currency = "IRR", amount, destination = "Wallet", reason = "ثبت تعهد پیش از اعتبار" }, key);
            await control.WalletEntered.WaitAsync(TimeSpan.FromSeconds(30));

            // The test wrapper has entered the call boundary but has not yet delegated to the real
            // Loyalty service; the intent is durable while the wallet ledger still has no movement.
            Assert.Equal(0L, await WalletMovementCountAsync($"refund:{key}"));

            var visible = Assert.IsType<RefundIntentSnapshot>(control.WalletIntentAtEntry);
            Assert.Equal(orderId, visible.OrderId);
            Assert.Equal(amount, visible.Amount);
            Assert.Equal(paymentCurrency, visible.Currency);
            Assert.NotNull(visible.PaymentTransactionId);
            Assert.Equal(PaymentTransactionStatus.Succeeded, visible.SourcePaymentStatus);
            Assert.Equal(await CustomerIdAsync(customer), visible.RecipientId);
            Assert.Equal(RefundDestination.Wallet, visible.RequestedDestination);
            Assert.Equal(RefundStatus.Requested, visible.Status);
            Assert.Null(visible.CompletedAt);

            using var destinationConflict = await backOffice.PostJsonAsync("/api/payments/refunds",
                new { orderId, currency = "IRR", amount, destination = "Gateway", reason = "تعارض مقصد" }, key);
            await destinationConflict.ExpectAsync(HttpStatusCode.Conflict,
                "reject a new-row replay with a different requested destination");
            Assert.Equal("idempotency.key_reused", await destinationConflict.ProblemCodeAsync());
            Assert.DoesNotContain(visible.RefundId.ToString(),
                await destinationConflict.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);

            using var replay = await backOffice.PostJsonAsync("/api/payments/refunds",
                new { orderId, currency = "IRR", amount, destination = "Wallet", reason = "تکرار فقط‌خواندنی" }, key);
            await replay.ExpectAsync(HttpStatusCode.OK, "replay while the first wallet call is paused");
            var replayBody = await replay.JsonAsync();
            Assert.Equal(visible.RefundId, replayBody.GetProperty("id").GetGuid());
            Assert.Equal("Requested", replayBody.GetProperty("status").GetString());
            Assert.Equal(1, control.WalletRefundCalls);

            control.ReleaseWallet();
            using var first = await firstTask;
            await first.ExpectAsync(HttpStatusCode.OK, "finish the initial wallet refund");
            Assert.Equal("Succeeded", (await first.JsonAsync()).GetProperty("status").GetString());
            Assert.Equal(1, control.WalletRefundCalls);
        }
        finally
        {
            control.ReleaseWallet();
        }
    }

    [Fact]
    public async Task Unknown_wallet_result_after_intent_commit_stays_reserved_and_replay_does_not_retry()
    {
        var (_, _, orderId, _) = await PaidBasketAsync(quantity: 1);
        var amount = await PaidAmountAsync(orderId);
        var key = $"intent-unknown-wallet-{Guid.NewGuid():N}";
        var control = new RefundConcurrencyControl();
        control.MakeWalletOutcomeUnknown();
        using var factory = new RefundConcurrencyApiFactory(control);
        using var client = factory.CreateClient();
        var backOffice = new Session(client, _fixture.BackOffice.AccessToken);

        var firstTask = backOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "IRR", amount, destination = "Wallet", reason = "نتیجهٔ نامعلوم" }, key);
        await control.WalletEntered.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Equal(RefundStatus.Requested, control.WalletIntentAtEntry?.Status);
        control.ReleaseWallet();
        using var first = await firstTask;
        await first.ExpectAsync(HttpStatusCode.OK, "keep an unknown wallet result pending");
        Assert.Equal("Requested", (await first.JsonAsync()).GetProperty("status").GetString());

        using var replay = await backOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "IRR", amount, destination = "Wallet", reason = "تکرار پس از نتیجهٔ نامعلوم" }, key);
        await replay.ExpectAsync(HttpStatusCode.OK, "read the pending result without retrying the wallet");
        Assert.Equal("Requested", (await replay.JsonAsync()).GetProperty("status").GetString());
        Assert.Equal(1, control.WalletRefundCalls);
        Assert.Equal(0L, await WalletMovementCountAsync($"refund:{key}"));

        using var overCap = await backOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "IRR", amount, destination = "Wallet", reason = "سقف رزروشده" },
            $"intent-unknown-cap-{Guid.NewGuid():N}");
        await overCap.ExpectAsync(HttpStatusCode.BadRequest, "keep the unresolved refund amount reserved");
        Assert.Equal("payment.already_refunded", await overCap.ProblemCodeAsync());
    }

    [Fact]
    public async Task Legacy_wallet_credit_with_refund_looking_key_is_not_attributable_to_a_payment_refund()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var amount = await PaidAmountAsync(orderId);
        var paymentCurrency = await CurrencyForLatestPaidPaymentAsync(orderId);
        var customerId = await CustomerIdAsync(customer);
        await SetWalletCurrencyAsync(customerId, "IRR");
        var walletAmount = paymentCurrency == "TOM" ? amount * 10m : amount;
        var unrelatedKey = $"refund:{Guid.NewGuid():N}";
        Assert.True((await CreditWalletAsync(customerId, walletAmount, "unrelated-credit", unrelatedKey)).Succeeded);
        var beforeWallet = await WalletSnapshotAsync(customerId);
        var beforeCounts = await FinancialAndAuditCountsAsync();

        var key = unrelatedKey["refund:".Length..];
        var control = new RefundConcurrencyControl();
        control.ReleaseWallet();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        using var client = factory.CreateClient();
        var backOffice = new Session(client, _fixture.BackOffice.AccessToken);
        using (var response = await backOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = paymentCurrency, amount, destination = "Wallet", reason = "کلید متنی legacy" }, key))
            await response.ExpectAsync(HttpStatusCode.OK, "keep an unlinked legacy movement from completing a new refund");

        var paymentRefund = Assert.Single(await RefundsForOrderAsync(orderId), item => item.IdempotencyKey == key);
        Assert.Equal(RefundStatus.Requested, paymentRefund.Status);
        Assert.Null(paymentRefund.CompletedAt);
        Assert.Equal(1, control.WalletRefundCalls); // The call was refused because an unlinked legacy row used that text key.
        Assert.Equal(beforeWallet, await WalletSnapshotAsync(customerId));
        await using (var scope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var reader = scope.ServiceProvider.GetRequiredService<IPaymentRefundWallet>();
            Assert.Null(await reader.FindAsync(paymentRefund.Id.Value));
            var evaluator = scope.ServiceProvider.GetRequiredService<RefundWalletEvidenceEvaluator>();
            Assert.Equal(RefundWalletEvidenceStatus.EvidenceNotFound,
                (await evaluator.EvaluateAsync(paymentRefund.Id.Value)).Status);
            var loyalty = scope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
            var legacy = await loyalty.Set<WalletTransaction>().AsNoTracking()
                .SingleAsync(item => item.IdempotencyKey == unrelatedKey);
            Assert.Null(legacy.PaymentRefundId);
            Assert.Equal("IRR", legacy.Currency);
        }
        Assert.Equal(0, control.GatewayRefundCalls);
        Assert.Equal(beforeCounts.Payments, (await FinancialAndAuditCountsAsync()).Payments);
        Assert.Equal(beforeCounts.Refunds + 1, (await FinancialAndAuditCountsAsync()).Refunds);
    }

    [Fact]
    public async Task Wallet_credit_commit_gap_is_readable_by_payment_refund_id_without_mutation()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var amount = await PaidAmountAsync(orderId);
        var paymentCurrency = await CurrencyForLatestPaidPaymentAsync(orderId);
        var customerId = await CustomerIdAsync(customer);
        await SetWalletCurrencyAsync(customerId, "IRR");
        var walletAmount = paymentCurrency == "TOM" ? amount * 10m : amount;
        var beforeWallet = await WalletSnapshotAsync(customerId);
        var key = $"wallet-linked-commit-gap-{Guid.NewGuid():N}";
        var control = new RefundConcurrencyControl();
        control.ReleaseWallet();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        using var client = factory.CreateClient();
        var backOffice = new Session(client, _fixture.BackOffice.AccessToken);
        var trigger = $"RejectRefundCompletion_{Guid.NewGuid():N}";
        await Sql.StatementAsync($"""
            CREATE TRIGGER [Payments].[{trigger}]
            ON [Payments].[Refunds]
            AFTER UPDATE
            AS
            BEGIN
                IF EXISTS (SELECT 1 FROM inserted WHERE [IdempotencyKey] = N'{key}' AND [Status] = 2)
                BEGIN
                    ;THROW 51131, 'Simulated Payments result persistence failure after wallet commit.', 1;
                END
            END
            """);

        try
        {
            using var response = await backOffice.PostJsonAsync("/api/payments/refunds",
                new { orderId, currency = paymentCurrency, amount, destination = "Wallet", reason = "پروب پیوند اعتبار" }, key);
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        }
        finally
        {
            await Sql.StatementAsync($"DROP TRIGGER [Payments].[{trigger}]");
        }

        var paymentRefund = Assert.Single(await RefundsForOrderAsync(orderId), item => item.IdempotencyKey == key);
        Assert.Equal(RefundStatus.Requested, paymentRefund.Status);
        Assert.Null(paymentRefund.CompletedAt);
        var beforeRead = await WalletSnapshotAsync(customerId);
        var beforeCalls = (control.WalletRefundCalls, control.GatewayRefundCalls);
        RefundWalletEvidenceEvaluation evaluation;
        await using (var scope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var evaluator = scope.ServiceProvider.GetRequiredService<RefundWalletEvidenceEvaluator>();
            evaluation = await evaluator.EvaluateAsync(paymentRefund.Id.Value);
        }
        Assert.Equal(RefundWalletEvidenceStatus.MatchingEvidence, evaluation.Status);
        Assert.Equal(paymentRefund.Id.Value, evaluation.RefundId);
        Assert.NotNull(evaluation.WalletTransactionId);
        Assert.Equal(customerId, evaluation.RefundBeneficiaryId);
        Assert.Equal(customerId, evaluation.EvidenceBeneficiaryId);
        Assert.Equal(amount, evaluation.RefundAmount);
        Assert.Equal(paymentCurrency, evaluation.RefundCurrency);
        Assert.Equal(amount, evaluation.EvidenceSourceRefundAmount);
        Assert.Equal(paymentCurrency, evaluation.EvidenceSourceRefundCurrency);
        Assert.Equal(walletAmount, evaluation.CreditedAmount);
        Assert.Equal("IRR", evaluation.CreditedCurrency);
        Assert.Equal(beforeWallet.Count + 1, beforeRead.Count);
        Assert.Equal(beforeWallet.Balance + walletAmount, beforeRead.Balance);

        await using (var scope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var freshRefund = await db.Set<Refund>().AsNoTracking().SingleAsync(item => item.Id == paymentRefund.Id);
            Assert.Equal(RefundStatus.Requested, freshRefund.Status);
            var evaluator = scope.ServiceProvider.GetRequiredService<RefundWalletEvidenceEvaluator>();
            Assert.Equal(evaluation, await evaluator.EvaluateAsync(paymentRefund.Id.Value));
        }
        Assert.Equal(beforeRead, await WalletSnapshotAsync(customerId));
        Assert.Equal((1, 0), beforeCalls);
        Assert.Equal(beforeCalls, (control.WalletRefundCalls, control.GatewayRefundCalls));
        Assert.Equal(1, control.WalletRefundCalls);
        Assert.Equal(0, control.GatewayRefundCalls);
        Assert.Equal(RefundStatus.Requested,
            Assert.Single(await RefundsForOrderAsync(orderId), item => item.Id == paymentRefund.Id).Status);
    }

    [Fact]
    public async Task Wallet_evidence_result_wins_atomically_over_the_initial_writer_without_repeating_credit()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var amount = await PaidAmountAsync(orderId);
        var paymentCurrency = await CurrencyForLatestPaidPaymentAsync(orderId);
        var customerId = await CustomerIdAsync(customer);
        await SetWalletCurrencyAsync(customerId, paymentCurrency);
        var walletBefore = await WalletSnapshotAsync(customerId);
        long returnsBefore;
        await using (var returnsScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var returns = returnsScope.ServiceProvider.GetRequiredService<ReturnsDbContext>();
            returnsBefore = await returns.Set<ReturnRequest>().AsNoTracking()
                .CountAsync(item => item.OrderId == orderId);
        }
        Assert.Equal(0, returnsBefore);
        var control = new RefundConcurrencyControl();
        control.ReleaseWallet();
        control.HoldAfterWalletCommit();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        using var client = factory.CreateClient();
        var backOffice = new Session(client, _fixture.BackOffice.AccessToken);
        var key = $"wallet-result-race-{Guid.NewGuid():N}";
        var detectedAt = new DateTimeOffset(2026, 12, 3, 10, 20, 30, TimeSpan.Zero);
        Task<HttpResponseMessage>? firstTask = null;

        try
        {
            firstTask = backOffice.PostJsonAsync("/api/payments/refunds",
                new { orderId, currency = paymentCurrency, amount, destination = "Wallet", reason = "رقابت ثبت نتیجه" }, key);
            await control.WalletCommitted.WaitAsync(TimeSpan.FromSeconds(30));

            var intent = Assert.IsType<RefundIntentSnapshot>(control.WalletIntentAtEntry);
            Assert.Equal(RefundStatus.Requested, intent.Status);
            Assert.Equal(amount, intent.Amount);
            Assert.Equal(paymentCurrency, intent.Currency);
            Assert.Equal(customerId, intent.RecipientId);
            var refundId = intent.RefundId;

            PaymentRefundCreditEvidence evidence;
            RefundResultWriteOutcome evidenceWrite;
            await using (var independentScope = factory.Services.CreateAsyncScope())
            {
                var reader = independentScope.ServiceProvider.GetRequiredService<IPaymentRefundWallet>();
                evidence = Assert.IsType<PaymentRefundCreditEvidence>(await reader.FindAsync(refundId));
                Assert.Equal(refundId, evidence.PaymentRefundId);
                Assert.Equal(customerId, evidence.UserId);
                Assert.Equal(amount, evidence.SourceRefundAmount);
                Assert.Equal(paymentCurrency, evidence.SourceRefundCurrency);
                Assert.Equal(amount, evidence.Amount);
                Assert.Equal(paymentCurrency, evidence.Currency);

                var writer = independentScope.ServiceProvider.GetRequiredService<IRefundResultWriter>();
                evidenceWrite = await writer.RecordWalletEvidenceAsync(refundId, detectedAt);
            }

            Assert.Equal(RefundResultWriteStatus.Recorded, evidenceWrite.Status);
            Assert.Equal(RefundStatus.Succeeded, evidenceWrite.PersistedRefund?.Status);
            Assert.Equal(RefundResultWriter.WalletMovementReference(evidence.WalletTransactionId),
                evidenceWrite.PersistedRefund?.Reference);
            Assert.Equal(detectedAt, evidenceWrite.PersistedRefund?.CompletedAt);

            control.ReleaseAfterWalletCommit();
            using var initialResponse = await firstTask;
            await initialResponse.ExpectAsync(HttpStatusCode.OK, "let the original writer observe the committed winner");
            Assert.Equal("Succeeded", (await initialResponse.JsonAsync()).GetProperty("status").GetString());

            Assert.Equal(new[] { RefundResultWriteStatus.Recorded, RefundResultWriteStatus.AlreadyRecorded },
                control.RefundResultWrites.OrderBy(status => status).ToArray());
            var finalRefund = Assert.Single(await RefundsForOrderAsync(orderId),
                item => item.Id == OnlineShop.Services.Payments.Domain.Refunds.StronglyTypeds.RefundId.From(refundId));
            Assert.Equal(RefundStatus.Succeeded, finalRefund.Status);
            Assert.Null(finalRefund.ReturnRequestId);
            Assert.Equal(RefundResultWriter.WalletMovementReference(evidence.WalletTransactionId), finalRefund.Reference);
            // The winner's timestamp survives although the delayed initial writer proposed another time.
            Assert.Equal(detectedAt, finalRefund.CompletedAt);

            var walletAfter = await WalletSnapshotAsync(customerId);
            Assert.Equal(walletBefore.Count + 1, walletAfter.Count);
            Assert.Equal(walletBefore.Balance + amount, walletAfter.Balance);
            Assert.Equal(amount, walletAfter.LedgerTotal - walletBefore.LedgerTotal);
            Assert.Equal(1, control.WalletRefundCalls); // one permitted initial credit; no second financial action
            Assert.Equal(0, control.GatewayRefundCalls);

            await using var returnsScope = factory.Services.CreateAsyncScope();
            var returns = returnsScope.ServiceProvider.GetRequiredService<ReturnsDbContext>();
            Assert.Equal(returnsBefore, await returns.Set<ReturnRequest>().AsNoTracking()
                .CountAsync(item => item.OrderId == orderId));
        }
        finally
        {
            control.ReleaseWallet();
            control.ReleaseAfterWalletCommit();
            if (firstTask is not null)
            {
                try { using var response = await firstTask; }
                catch { /* preserve the test's primary failure while unblocking the request */ }
            }
        }
    }

    [Fact]
    public async Task Concurrent_completion_attempts_for_one_wallet_refund_persist_one_credit_and_result()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var customerId = await CustomerIdAsync(customer);
        var amount = await PaidAmountAsync(orderId);
        var currency = await CurrencyForLatestPaidPaymentAsync(orderId);
        await SetWalletCurrencyAsync(customerId, currency);
        var walletBefore = await WalletSnapshotAsync(customerId);
        var key = $"concurrent-completion-{Guid.NewGuid():N}";
        var refundId = await SeedRequestedRefundAsync(orderId, amount, currency, key, customerId);

        var control = new RefundConcurrencyControl();
        control.ReleaseWallet();
        control.HoldAfterWalletCommit();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);

        async Task<(RefundCompletionResult Completion, RefundResultWriteOutcome Write)> CompleteAndPersistAsync()
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var refund = await db.Set<Refund>().SingleAsync(item => item.Id == RefundId.From(refundId));
            var completion = await scope.ServiceProvider.GetRequiredService<RefundCompletionService>()
                .CompleteAsync(refund, customerId, null, DateTimeOffset.UtcNow, CancellationToken.None);
            Assert.True(completion.Succeeded, completion.ErrorCode);

            var write = await scope.ServiceProvider.GetRequiredService<IRefundResultWriter>()
                .RecordInitialWalletResultAsync(refund, refund, RefundDestination.Wallet);
            return (completion, write);
        }

        Task<(RefundCompletionResult Completion, RefundResultWriteOutcome Write)>? firstTask = null;
        (RefundCompletionResult Completion, RefundResultWriteOutcome Write) secondRun;
        (RefundCompletionResult Completion, RefundResultWriteOutcome Write) firstRun;
        try
        {
            firstTask = CompleteAndPersistAsync();
            await control.WalletCommitted.WaitAsync(TimeSpan.FromSeconds(30));

            // The first completion has committed its wallet movement but is paused before reading its
            // evidence and writing the Payments result. Run a second completion against a fresh scope.
            secondRun = await CompleteAndPersistAsync().WaitAsync(TimeSpan.FromSeconds(30));
            control.ReleaseAfterWalletCommit();
            firstRun = await firstTask.WaitAsync(TimeSpan.FromSeconds(30));
        }
        finally
        {
            control.ReleaseWallet();
            control.ReleaseAfterWalletCommit();
            if (firstTask is not null)
            {
                try { await firstTask; }
                catch { /* preserve the test's primary failure while unblocking the completion */ }
            }
        }

        Assert.True(firstRun.Completion.Succeeded);
        Assert.True(secondRun.Completion.Succeeded);
        Assert.Equal(RefundResultWriteStatus.Recorded, secondRun.Write.Status);
        Assert.Equal(RefundResultWriteStatus.AlreadyRecorded, firstRun.Write.Status);
        Assert.Equal(2, control.WalletRefundCalls);
        Assert.Equal(new[] { RefundResultWriteStatus.Recorded, RefundResultWriteStatus.AlreadyRecorded },
            control.RefundResultWrites);

        var persistedRefund = Assert.Single(await RefundsForOrderAsync(orderId), item => item.Id == RefundId.From(refundId));
        Assert.Equal(RefundStatus.Succeeded, persistedRefund.Status);
        Assert.NotNull(persistedRefund.CompletedAt);
        var walletAfter = await WalletSnapshotAsync(customerId);
        Assert.Equal(walletBefore.Count + 1, walletAfter.Count);
        Assert.Equal(walletBefore.Balance + amount, walletAfter.Balance);
        Assert.Equal(amount, walletAfter.LedgerTotal - walletBefore.LedgerTotal);
        Assert.Equal(1L, await WalletMovementCountAsync($"refund:{key}"));

        var movement = await WalletMovementAsync($"refund:{key}");
        Assert.Equal(refundId, movement.PaymentRefundId);
        Assert.Equal(customerId, movement.UserId);
        Assert.Equal(amount, movement.Amount);
        Assert.Equal(currency, movement.Currency);
        Assert.Equal(RefundResultWriter.WalletMovementReference(movement.Id), persistedRefund.Reference);
    }

    [Fact]
    public async Task Wallet_refund_completion_retry_after_result_write_failure_reuses_the_committed_credit()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var customerId = await CustomerIdAsync(customer);
        var amount = await PaidAmountAsync(orderId);
        var currency = await CurrencyForLatestPaidPaymentAsync(orderId);
        await SetWalletCurrencyAsync(customerId, currency);
        var walletBefore = await WalletSnapshotAsync(customerId);
        var key = $"completion-retry-{Guid.NewGuid():N}";
        var refundId = await SeedRequestedRefundAsync(orderId, amount, currency, key, customerId);

        var control = new RefundConcurrencyControl();
        control.ReleaseWallet();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        async Task<(RefundCompletionResult Completion, RefundResultWriteOutcome Write)> CompleteAndPersistAsync()
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var refund = await db.Set<Refund>().SingleAsync(item => item.Id == RefundId.From(refundId));
            var completion = await scope.ServiceProvider.GetRequiredService<RefundCompletionService>()
                .CompleteAsync(refund, customerId, null, DateTimeOffset.UtcNow, CancellationToken.None);
            Assert.True(completion.Succeeded, completion.ErrorCode);

            var write = await scope.ServiceProvider.GetRequiredService<IRefundResultWriter>()
                .RecordInitialWalletResultAsync(refund, refund, RefundDestination.Wallet);
            return (completion, write);
        }

        var trigger = $"RejectCompletionRetry_{Guid.NewGuid():N}";
        await Sql.StatementAsync($"""
            CREATE TRIGGER [Payments].[{trigger}]
            ON [Payments].[Refunds]
            AFTER UPDATE
            AS
            BEGIN
                IF EXISTS (SELECT 1 FROM inserted WHERE [Id] = '{refundId}' AND [Status] = 2)
                BEGIN
                    ;THROW 51132, 'Simulated result-write failure after wallet credit.', 1;
                END
            END
            """);

        Exception? initialFailure;
        try
        {
            initialFailure = await Record.ExceptionAsync(async () =>
            {
                await CompleteAndPersistAsync();
            });
        }
        finally
        {
            await Sql.StatementAsync($"DROP TRIGGER [Payments].[{trigger}]");
        }

        Assert.NotNull(initialFailure);
        Assert.Contains("Simulated result-write failure after wallet credit", initialFailure.ToString(),
            StringComparison.Ordinal);
        var pending = Assert.Single(await RefundsForOrderAsync(orderId), item => item.Id == RefundId.From(refundId));
        Assert.Equal(RefundStatus.Requested, pending.Status);
        Assert.Null(pending.CompletedAt);
        var afterFailure = await WalletSnapshotAsync(customerId);
        Assert.Equal(walletBefore.Count + 1, afterFailure.Count);
        Assert.Equal(walletBefore.Balance + amount, afterFailure.Balance);
        Assert.Equal(1L, await WalletMovementCountAsync($"refund:{key}"));

        var retry = await CompleteAndPersistAsync();
        Assert.True(retry.Completion.Succeeded);
        Assert.Equal(RefundResultWriteStatus.Recorded, retry.Write.Status);
        var completed = Assert.Single(await RefundsForOrderAsync(orderId), item => item.Id == RefundId.From(refundId));
        Assert.Equal(RefundStatus.Succeeded, completed.Status);
        Assert.NotNull(completed.CompletedAt);
        var afterRetry = await WalletSnapshotAsync(customerId);
        Assert.Equal(afterFailure.Count, afterRetry.Count);
        Assert.Equal(afterFailure.Balance, afterRetry.Balance);
        Assert.Equal(afterFailure.LedgerTotal, afterRetry.LedgerTotal);
        Assert.Equal(2, control.WalletRefundCalls);
        Assert.Equal(new[] { RefundResultWriteStatus.Recorded }, control.RefundResultWrites);
        Assert.Equal(1L, await WalletMovementCountAsync($"refund:{key}"));

        var movement = await WalletMovementAsync($"refund:{key}");
        Assert.Equal(refundId, movement.PaymentRefundId);
        Assert.Equal(RefundResultWriter.WalletMovementReference(movement.Id), completed.Reference);
    }

    [Fact]
    public async Task Wallet_refund_completion_crash_after_credit_commit_recovers_without_double_credit()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var customerId = await CustomerIdAsync(customer);
        var amount = await PaidAmountAsync(orderId);
        var currency = await CurrencyForLatestPaidPaymentAsync(orderId);
        await SetWalletCurrencyAsync(customerId, currency);
        var walletBefore = await WalletSnapshotAsync(customerId);
        var key = $"completion-crash-{Guid.NewGuid():N}";
        var refundId = await SeedRequestedRefundAsync(orderId, amount, currency, key, customerId);

        var control = new RefundConcurrencyControl();
        control.ReleaseWallet();
        control.HoldAfterWalletCommit();
        using var factory = new RefundConcurrencyApiFactory(control, disablePaymentVerificationWorker: true);
        var interruptedScope = factory.Services.CreateAsyncScope();
        Task<RefundCompletionResult>? interruptedCompletion = null;
        var scopeDisposed = false;
        try
        {
            var db = interruptedScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var refund = await db.Set<Refund>().SingleAsync(item => item.Id == RefundId.From(refundId));
            interruptedCompletion = interruptedScope.ServiceProvider
                .GetRequiredService<RefundCompletionService>()
                .CompleteAsync(refund, customerId, null, DateTimeOffset.UtcNow, CancellationToken.None);

            await control.WalletCommitted.WaitAsync(TimeSpan.FromSeconds(30));
            await interruptedScope.DisposeAsync();
            scopeDisposed = true;
            control.ReleaseAfterWalletCommit();

            var interruptedResult = await interruptedCompletion.WaitAsync(TimeSpan.FromSeconds(30));
            Assert.False(interruptedResult.Succeeded);
            Assert.Equal(RefundCompletionService.Pending, interruptedResult.ErrorCode);
        }
        finally
        {
            control.ReleaseWallet();
            control.ReleaseAfterWalletCommit();
            if (!scopeDisposed) await interruptedScope.DisposeAsync();
            if (interruptedCompletion is not null)
            {
                try { await interruptedCompletion; }
                catch { /* preserve the test's primary failure while unblocking the completion */ }
            }
        }

        var pendingRefund = Assert.Single(await RefundsForOrderAsync(orderId), item => item.Id == RefundId.From(refundId));
        Assert.Equal(RefundStatus.Requested, pendingRefund.Status);
        Assert.Null(pendingRefund.CompletedAt);
        var afterInterruptedCompletion = await WalletSnapshotAsync(customerId);
        Assert.Equal(walletBefore.Count + 1, afterInterruptedCompletion.Count);
        Assert.Equal(walletBefore.Balance + amount, afterInterruptedCompletion.Balance);
        Assert.Equal(1L, await WalletMovementCountAsync($"refund:{key}"));

        RefundResultWriteOutcome recovery;
        await using (var recoveryScope = factory.Services.CreateAsyncScope())
        {
            var writer = recoveryScope.ServiceProvider.GetRequiredService<IRefundResultWriter>();
            recovery = await writer.RecordWalletEvidenceAsync(refundId, DateTimeOffset.UtcNow);
        }

        Assert.Equal(RefundResultWriteStatus.Recorded, recovery.Status);
        Assert.Equal(RefundStatus.Succeeded, recovery.PersistedRefund?.Status);
        var completed = Assert.Single(await RefundsForOrderAsync(orderId), item => item.Id == RefundId.From(refundId));
        Assert.Equal(RefundStatus.Succeeded, completed.Status);
        Assert.NotNull(completed.CompletedAt);
        var walletAfterRecovery = await WalletSnapshotAsync(customerId);
        Assert.Equal(afterInterruptedCompletion.Count, walletAfterRecovery.Count);
        Assert.Equal(afterInterruptedCompletion.Balance, walletAfterRecovery.Balance);
        Assert.Equal(afterInterruptedCompletion.LedgerTotal, walletAfterRecovery.LedgerTotal);
        Assert.Equal(1, control.WalletRefundCalls);
        Assert.Equal(new[] { RefundResultWriteStatus.Recorded }, control.RefundResultWrites);

        var movement = await WalletMovementAsync($"refund:{key}");
        Assert.Equal(refundId, movement.PaymentRefundId);
        Assert.Equal(customerId, movement.UserId);
        Assert.Equal(amount, movement.Amount);
        Assert.Equal(currency, movement.Currency);
        Assert.Equal(RefundResultWriter.WalletMovementReference(movement.Id), completed.Reference);
    }

    [Theory]
    [InlineData("owner")]
    [InlineData("amount")]
    public async Task Wallet_refund_recovery_rejects_conflicting_evidence_and_keeps_refund_pending(string mismatch)
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var customerId = await CustomerIdAsync(customer);
        var amount = await PaidAmountAsync(orderId);
        var currency = await CurrencyForLatestPaidPaymentAsync(orderId);
        var refundId = await SeedRequestedRefundAsync(orderId, amount, currency,
            $"conflicting-evidence-{mismatch}-{Guid.NewGuid():N}", customerId);
        var key = (await RefundsForOrderAsync(orderId)).Single(item => item.Id == RefundId.From(refundId)).IdempotencyKey;
        var evidenceOwnerId = mismatch == "owner" ? Guid.NewGuid() : customerId;
        var evidenceAmount = mismatch == "amount" ? amount + 1m : amount;
        await SetWalletCurrencyAsync(evidenceOwnerId, currency);

        await using (var walletScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var wallet = walletScope.ServiceProvider.GetRequiredService<IPaymentRefundWallet>();
            var evidence = await wallet.CreditAsync(refundId, evidenceOwnerId, evidenceAmount, currency,
                "test-only conflicting refund evidence", $"wallet:{key}", $"refund:{key}");
            Assert.True(evidence.Succeeded, evidence.ErrorCode);
        }

        RefundResultWriteOutcome recovery;
        await using (var recoveryScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var writer = recoveryScope.ServiceProvider.GetRequiredService<IRefundResultWriter>();
            recovery = await writer.RecordWalletEvidenceAsync(refundId, DateTimeOffset.UtcNow);
        }

        Assert.Equal(RefundResultWriteStatus.EvidenceRejected, recovery.Status);
        Assert.Equal(RefundStatus.Requested, recovery.PersistedRefund?.Status);
        var persisted = Assert.Single(await RefundsForOrderAsync(orderId), item => item.Id == RefundId.From(refundId));
        Assert.Equal(RefundStatus.Requested, persisted.Status);
        Assert.Null(persisted.CompletedAt);
        Assert.Equal(1L, await WalletMovementCountAsync($"refund:{key}"));
        var movement = await WalletMovementAsync($"refund:{key}");
        Assert.Equal(refundId, movement.PaymentRefundId);
        Assert.Equal(evidenceOwnerId, movement.UserId);
        Assert.Equal(evidenceAmount, movement.Amount);
    }

    [Fact]
    public async Task Refund_result_writer_rejects_a_different_receipt_after_another_writer_succeeded()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var customerId = await CustomerIdAsync(customer);
        var walletBefore = await WalletSnapshotAsync(customerId);
        Refund candidate;
        Refund committedIntent;

        await using (var seedScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var db = seedScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var payment = await db.Set<PaymentTransaction>().AsNoTracking()
                .SingleAsync(item => item.OrderId == orderId && item.Status == PaymentTransactionStatus.Succeeded);
            candidate = Refund.Request(orderId, payment.Id.Value, payment.Amount / 2m, payment.Currency,
                RefundDestination.Wallet, "conflicting result writer test", $"result-conflict-{Guid.NewGuid():N}",
                DateTimeOffset.UtcNow, customerId, RefundDestination.Wallet);
            db.Add(candidate);
            await db.SaveChangesAsync();
        }

        await using (var intentScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var db = intentScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            committedIntent = await db.Set<Refund>().AsNoTracking().SingleAsync(item => item.Id == candidate.Id);
        }

        var originalReceipt = $"wallet-movement:{Guid.NewGuid():N}";
        var candidateReceipt = $"wallet-movement:{Guid.NewGuid():N}";
        var originalCompletedAt = new DateTimeOffset(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);
        candidate.CompleteWalletCredit(originalReceipt, originalCompletedAt);

        RefundResultWriteOutcome firstWrite;
        RefundResultWriteOutcome conflictingWrite;
        await using (var writerScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var writer = writerScope.ServiceProvider.GetRequiredService<IRefundResultWriter>();
            firstWrite = await writer.RecordInitialWalletResultAsync(committedIntent, candidate,
                RefundDestination.Wallet);

            typeof(Refund).GetProperty(nameof(Refund.Reference))!
                .SetValue(candidate, candidateReceipt);
            conflictingWrite = await writer.RecordInitialWalletResultAsync(committedIntent, candidate,
                RefundDestination.Wallet);
        }

        Assert.Equal(RefundResultWriteStatus.Recorded, firstWrite.Status);
        Assert.Equal(RefundResultWriteStatus.Conflict, conflictingWrite.Status);
        Assert.NotEqual(RefundResultWriteStatus.AlreadyRecorded, conflictingWrite.Status);
        Assert.Equal(RefundStatus.Succeeded, conflictingWrite.PersistedRefund?.Status);
        Assert.Equal(originalReceipt, conflictingWrite.PersistedRefund?.Reference);
        Assert.Equal(originalCompletedAt, conflictingWrite.PersistedRefund?.CompletedAt);

        await using (var verificationScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var db = verificationScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var persisted = await db.Set<Refund>().AsNoTracking().SingleAsync(item => item.Id == candidate.Id);
            Assert.Equal(RefundStatus.Succeeded, persisted.Status);
            Assert.Equal(originalReceipt, persisted.Reference);
            Assert.Equal(originalCompletedAt, persisted.CompletedAt);
        }

        Assert.Equal(walletBefore, await WalletSnapshotAsync(customerId));
    }

    [Fact]
    public async Task Payment_refund_wallet_idempotency_is_global_and_rejects_conflicting_reuse()
    {
        var owner = Guid.NewGuid();
        var otherOwner = Guid.NewGuid();
        var paymentRefundId = Guid.NewGuid();
        const decimal amount = 321m;
        var key = $"refund:{paymentRefundId:N}";
        await SetWalletCurrencyAsync(owner, "IRR");
        await SetWalletCurrencyAsync(otherOwner, "IRR");

        async Task<WalletMovement> CreditAsync(Guid userId, decimal creditAmount) {
            await using var scope = _fixture.Factory.Services.CreateAsyncScope();
            var wallet = scope.ServiceProvider.GetRequiredService<IPaymentRefundWallet>();
            return await wallet.CreditAsync(paymentRefundId, userId, creditAmount, "IRR", "refund test",
                $"wallet:{paymentRefundId:N}", key);
        }

        var results = await Task.WhenAll(CreditAsync(owner, amount), CreditAsync(owner, amount));
        Assert.All(results, result => Assert.True(result.Succeeded));
        var initialBalance = await WalletBalanceAsync(owner);
        Assert.Equal(amount, initialBalance);
        var evidence = await ReadPaymentRefundCreditAsync(paymentRefundId);
        Assert.NotNull(evidence);
        Assert.Equal(owner, evidence.UserId);
        Assert.Equal(amount, evidence.Amount);
        Assert.Equal("IRR", evidence.Currency);

        var afterConflictOwner = await CreditAsync(otherOwner, amount);
        var afterConflictAmount = await CreditAsync(owner, amount + 1);
        Assert.False(afterConflictOwner.Succeeded);
        Assert.False(afterConflictAmount.Succeeded);
        Assert.Equal(initialBalance, await WalletBalanceAsync(owner));
        Assert.Equal(0m, await WalletBalanceAsync(otherOwner));
        Assert.Equal(evidence, await ReadPaymentRefundCreditAsync(paymentRefundId));
        await using var finalScope = _fixture.Factory.Services.CreateAsyncScope();
        var loyalty = finalScope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
        Assert.Equal(1, await loyalty.Set<WalletTransaction>().AsNoTracking()
            .CountAsync(row => row.PaymentRefundId == paymentRefundId));
    }

    [Fact]
    public async Task Payment_refund_evidence_returns_the_persisted_wallet_currency_and_converted_amount()
    {
        var owner = Guid.NewGuid();
        var paymentRefundId = Guid.NewGuid();
        await SetWalletCurrencyAsync(owner, "TOM");

        await using (var scope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var wallet = scope.ServiceProvider.GetRequiredService<IPaymentRefundWallet>();
            var result = await wallet.CreditAsync(paymentRefundId, owner, 20_000m, "IRR", "currency evidence",
                $"wallet:{paymentRefundId:N}", $"refund:{paymentRefundId:N}");
            Assert.True(result.Succeeded);
        }

        var evidence = Assert.IsType<PaymentRefundCreditEvidence>(
            await ReadPaymentRefundCreditAsync(paymentRefundId));
        Assert.Equal(owner, evidence.UserId);
        Assert.Equal(2_000m, evidence.Amount);
        Assert.Equal("TOM", evidence.Currency);
        Assert.Equal(2_000m, await WalletBalanceAsync(owner));

        await using var verifyScope = _fixture.Factory.Services.CreateAsyncScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
        var movement = await db.Set<WalletTransaction>().AsNoTracking()
            .SingleAsync(row => row.PaymentRefundId == paymentRefundId);
        Assert.Equal(20_000m, movement.PaymentRefundAmount);
        Assert.Equal("IRR", movement.PaymentRefundCurrency);
        Assert.Equal(2_000m, movement.Amount);
        Assert.Equal("TOM", movement.Currency);
    }

    [Fact]
    public async Task Gateway_refund_double_observes_the_committed_requested_intent_before_call()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var amount = await PaidAmountAsync(orderId);
        var paymentCurrency = await CurrencyForLatestPaidPaymentAsync(orderId);
        var key = $"intent-before-gateway-{Guid.NewGuid():N}";
        var control = new RefundConcurrencyControl();
        using var factory = new RefundConcurrencyApiFactory(control);
        using var client = factory.CreateClient();
        var backOffice = new Session(client, _fixture.BackOffice.AccessToken);

        try
        {
            var firstTask = backOffice.PostJsonAsync("/api/payments/refunds",
                new { orderId, currency = "IRR", amount, destination = "Gateway", reason = "بازپرداخت درگاه" }, key);
            await control.GatewayEntered.WaitAsync(TimeSpan.FromSeconds(30));
            var visible = Assert.IsType<RefundIntentSnapshot>(control.GatewayIntentAtEntry);
            Assert.Equal(orderId, visible.OrderId);
            Assert.Equal(amount, visible.Amount);
            Assert.Equal(paymentCurrency, visible.Currency);
            Assert.Equal(await CustomerIdAsync(customer), visible.RecipientId);
            Assert.Equal(RefundDestination.Gateway, visible.RequestedDestination);
            Assert.Equal(RefundStatus.Requested, visible.Status);
            Assert.Equal(1, control.GatewayRefundCalls);
            control.ReleaseGateway();
            using var response = await firstTask;
            await response.ExpectAsync(HttpStatusCode.OK, "complete the gateway refund after intent commit");
            Assert.Equal("Succeeded", (await response.JsonAsync()).GetProperty("status").GetString());
        }
        finally
        {
            control.ReleaseGateway();
        }
    }

    [Fact]
    public async Task Duplicate_payment_callback_commits_second_payment_refund_and_request_audit_before_wallet_call()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        var first = await TestData.StartPaymentAsync(customer, orderId, channel);
        var second = await CreateAdditionalAcceptedPaymentAsync(orderId, channel, first.Token);
        await (await TestData.ConfirmPaymentAsync(customer, first.Token, first.Signature))
            .ExpectAsync(HttpStatusCode.OK, "settle the first payment");

        var firstAmount = await Sql.ScalarAsync(
            "SELECT [Amount] FROM [Payments].[PaymentTransactions] WHERE [Token] = @token",
            ("@token", first.Token));
        var secondAmount = await Sql.ScalarAsync(
            "SELECT [Amount] FROM [Payments].[PaymentTransactions] WHERE [Token] = @token",
            ("@token", second.Token));
        string secondCurrency;
        await using (var currencyScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var payments = currencyScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            secondCurrency = await payments.Set<PaymentTransaction>().AsNoTracking()
                .Where(item => item.Token == second.Token).Select(item => item.Currency).SingleAsync();
        }
        Assert.True(secondAmount > firstAmount / 2m,
            "Without the second payment, the pre-existing Requested amount must leave too little cap for this refund.");

        var customerId = await CustomerIdAsync(customer);
        var pendingKey = $"callback-cap-reservation-{Guid.NewGuid():N}";
        await using (var scope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var firstPayment = await db.Set<PaymentTransaction>().AsNoTracking()
                .Where(item => item.Token == first.Token).Select(item => item.Id).SingleAsync();
            var firstPaymentId = firstPayment.Value;
            var existing = Refund.Request(orderId, firstPaymentId, firstAmount / 2m, secondCurrency,
                RefundDestination.Wallet, "رزرو قبلی تست سقف", pendingKey, DateTimeOffset.UtcNow, customerId,
                RefundDestination.Wallet);
            db.Set<Refund>().Add(existing);
            await db.SaveChangesAsync();
        }
        Assert.True(firstAmount - firstAmount / 2m < secondAmount,
            "The callback refund must not fit under the cap until the second payment is included.");

        Guid secondPaymentId;
        await using (var paymentScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var payments = paymentScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var secondPayment = await payments.Set<PaymentTransaction>().AsNoTracking()
                .Where(item => item.Token == second.Token).Select(item => item.Id).SingleAsync();
            secondPaymentId = secondPayment.Value;
        }
        var control = new RefundConcurrencyControl();
        using var factory = new RefundConcurrencyApiFactory(control);
        using var client = factory.CreateClient();
        var callbackSession = new Session(client, _fixture.Customer.AccessToken);
        try
        {
            var callbackTask = TestData.ConfirmPaymentAsync(callbackSession, second.Token, second.Signature);
            await control.WalletEntered.WaitAsync(TimeSpan.FromSeconds(30));
            var visible = Assert.IsType<RefundIntentSnapshot>(control.WalletIntentAtEntry);
            Assert.Equal(orderId, visible.OrderId);
            Assert.Equal(secondAmount, visible.Amount);
            Assert.Equal(secondCurrency, visible.Currency);
            Assert.Equal(customerId, visible.RecipientId);
            Assert.Equal(RefundDestination.Wallet, visible.RequestedDestination);
            Assert.Equal(RefundStatus.Requested, visible.Status);
            Assert.Equal(secondPaymentId, visible.PaymentTransactionId);
            Assert.Equal("overpaid:refund-requested", visible.CallbackOutcome);
            Assert.Equal(PaymentTransactionStatus.Succeeded, visible.SourcePaymentStatus);

            control.ReleaseWallet();
            using var response = await callbackTask;
            await response.ExpectAsync(HttpStatusCode.OK, "commit duplicate payment and refund intent");
            var persistedPayment = await Sql.ScalarAsync(
                "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] WHERE [Id] = @id AND [Status] = 2",
                ("@id", secondPaymentId));
            Assert.Equal(1m, persistedPayment);
        }
        finally
        {
            control.ReleaseWallet();
        }
    }

    [Fact]
    public async Task Duplicate_payment_callback_rollback_before_commit_leaves_no_refund_audit_or_wallet_call()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        var first = await TestData.StartPaymentAsync(customer, orderId, channel);
        var second = await CreateAdditionalAcceptedPaymentAsync(orderId, channel, first.Token);
        await (await TestData.ConfirmPaymentAsync(customer, first.Token, first.Signature))
            .ExpectAsync(HttpStatusCode.OK, "settle the first payment");
        var firstBefore = await PaymentSnapshotAsync(first.Token);
        var secondBefore = await PaymentSnapshotAsync(second.Token);

        const string trigger = "TR_TestRejectOverpaymentRefundAudit";
        await Sql.StatementAsync($"""
            CREATE TRIGGER [Payments].[{trigger}]
            ON [Payments].[GatewayCallbacks]
            AFTER INSERT
            AS
            BEGIN
                IF EXISTS (SELECT 1 FROM inserted WHERE [Outcome] = N'overpaid:refund-requested')
                    THROW 51077, 'intentional integration-test rollback', 1;
            END;
            """);

        var control = new RefundConcurrencyControl();
        using var factory = new RefundConcurrencyApiFactory(control);
        using var client = factory.CreateClient();
        var callbackSession = new Session(client, _fixture.Customer.AccessToken);
        var key = $"overpay:{second.Token}";
        try
        {
            using var response = await TestData.ConfirmPaymentAsync(callbackSession, second.Token, second.Signature);
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.Equal(0, control.WalletRefundCalls);
            Assert.Equal(0, control.GatewayRefundCalls);
            Assert.Equal(firstBefore, await PaymentSnapshotAsync(first.Token));
            Assert.Equal(secondBefore, await PaymentSnapshotAsync(second.Token));
            Assert.Equal(PaymentTransactionStatus.Pending, secondBefore.Status);
            Assert.Equal(1L, await Sql.CountAsync(
                "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] WHERE [Token] = @token AND [Status] = 1",
                ("@token", second.Token)));
            Assert.Equal(1L, await Sql.CountAsync(
                "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] WHERE [Token] = @token AND [Status] = 2",
                ("@token", first.Token)));
            Assert.Equal(0L, await Sql.CountAsync(
                "SELECT COUNT(*) FROM [Payments].[Refunds] WHERE [IdempotencyKey] = @key", ("@key", key)));
            Assert.Equal(0L, await Sql.CountAsync(
                "SELECT COUNT(*) FROM [Payments].[GatewayCallbacks] WHERE [Token] = @token AND [Outcome] = N'overpaid:refund-requested'",
                ("@token", second.Token)));
        }
        finally
        {
            await Sql.StatementAsync($"DROP TRIGGER [Payments].[{trigger}];");
        }
    }

    [Fact]
    public async Task Repeating_a_refund_sequentially_with_the_same_key_returns_one_refund_and_one_credit()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var customerId = await CustomerIdAsync(customer);
        await SetWalletCurrencyAsync(customerId, "TOM");
        var amount = await Sql.ScalarAsync(
            "SELECT COALESCE(SUM([Amount]), 0) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order AND [Status] = 2",
            ("@order", orderId));
        var key = $"same-refund-sequential-{Guid.NewGuid():N}";
        var request = new { orderId, currency = "IRR", amount, destination = "Wallet", reason = "تست تکرار ترتیبی" };

        var first = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds", request, key);
        await first.ExpectAsync(HttpStatusCode.OK, "create the first keyed refund");
        var firstId = (await first.JsonAsync()).GetProperty("id").GetGuid();
        var replay = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds", request, key);
        await replay.ExpectAsync(HttpStatusCode.OK, "replay the keyed refund");
        var replayId = (await replay.JsonAsync()).GetProperty("id").GetGuid();

        Assert.Equal(firstId, replayId);
        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[Refunds] WHERE [OrderId] = @order AND [IdempotencyKey] = @key AND [Status] = 2 AND [Amount] = @amount",
            ("@order", orderId), ("@key", key), ("@amount", amount)));
        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Loyalty].[WalletTransactions] wallet INNER JOIN [Orders].[Orders] orders ON orders.[CustomerId] = wallet.[UserId] WHERE orders.[Id] = @order AND wallet.[IdempotencyKey] = @key AND wallet.[Amount] = @amount",
            ("@order", orderId), ("@key", $"refund:{key}"), ("@amount", amount / 10m)));
    }

    [Theory]
    [InlineData("order")]
    [InlineData("amount")]
    public async Task Reusing_a_registered_refund_key_for_a_different_financial_request_is_a_private_conflict(
        string mismatch)
    {
        var (_, _, originalOrderId, _) = await PaidBasketAsync(quantity: 1);
        var requestedOrderId = mismatch == "order"
            ? (await PaidBasketAsync(quantity: 1)).OrderId
            : originalOrderId;
        var key = $"refund-key-conflict-{mismatch}-{Guid.NewGuid():N}";
        const decimal originalAmount = 123.45m;
        var requestedAmount = mismatch == "amount" ? 234.56m : originalAmount;
        var oldReference = $"prior-refund-reference-{Guid.NewGuid():N}";
        Guid originalRefundId;
        DateTimeOffset originalCreatedAt;
        string originalCurrency;

        await using (var seedScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var db = seedScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var payment = await db.Set<PaymentTransaction>()
                .Where(item => item.OrderId == originalOrderId && item.Status == PaymentTransactionStatus.Succeeded)
                .OrderByDescending(item => item.SettledAt)
                .FirstAsync();
            var prior = Refund.Request(originalOrderId, payment.Id.Value, originalAmount, payment.Currency,
                RefundDestination.Gateway, "Fixture for registered refund key collision", key,
                DateTimeOffset.UtcNow.AddHours(-25));
            prior.Complete(oldReference, DateTimeOffset.UtcNow.AddHours(-25));
            originalRefundId = prior.Id.Value;
            originalCreatedAt = prior.CreatedAt;
            originalCurrency = prior.Currency;
            db.Set<Refund>().Add(prior);
            await db.SaveChangesAsync();
        }

        var response = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId = requestedOrderId, currency = "IRR", amount = requestedAmount, destination = "Gateway", reason = "متن متفاوت" },
            key);
        await response.ExpectAsync(HttpStatusCode.Conflict, "reject a reused refund key with a different request");
        Assert.Equal("idempotency.key_reused", await response.ProblemCodeAsync());
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(originalRefundId.ToString(), body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(originalOrderId.ToString(), body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(oldReference, body, StringComparison.Ordinal);
        Assert.DoesNotContain("123.45", body,
            StringComparison.Ordinal);

        // A fresh context proves the collision did not mutate the original row or append another liability.
        await using (var verifyScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var db = verifyScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var rows = await db.Set<Refund>().AsNoTracking().Where(item => item.IdempotencyKey == key).ToListAsync();
            var prior = Assert.Single(rows);
            Assert.Equal(originalRefundId, prior.Id.Value);
            Assert.Equal(originalOrderId, prior.OrderId);
            Assert.Equal(originalAmount, prior.Amount);
            Assert.Equal(originalCurrency, prior.Currency);
            Assert.Equal(RefundDestination.Gateway, prior.Destination);
            Assert.Equal(RefundStatus.Succeeded, prior.Status);
            Assert.Equal(oldReference, prior.Reference);
            Assert.Equal(originalCreatedAt, prior.CreatedAt);
        }
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Loyalty].[WalletTransactions] WHERE [IdempotencyKey] = @key",
            ("@key", $"refund:{key}")));
    }

    [Fact]
    public async Task Matching_replay_after_24_hours_returns_the_current_requested_state_and_keeps_the_cap_reserved()
    {
        var (_, _, orderId, _) = await PaidBasketAsync(quantity: 1);
        var key = $"refund-old-requested-{Guid.NewGuid():N}";
        const decimal amount = 1m;
        const decimal sameRegisteredAmount = 1.004m;
        Guid refundId;
        DateTimeOffset createdAt;

        await using (var seedScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var db = seedScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var payment = await db.Set<PaymentTransaction>()
                .Where(item => item.OrderId == orderId && item.Status == PaymentTransactionStatus.Succeeded)
                .OrderByDescending(item => item.SettledAt)
                .FirstAsync();
            var requested = Refund.Request(orderId, payment.Id.Value, amount, payment.Currency,
                RefundDestination.Wallet, "Old pending refund fixture", key, DateTimeOffset.UtcNow.AddHours(-25));
            refundId = requested.Id.Value;
            createdAt = requested.CreatedAt;
            db.Set<Refund>().Add(requested);
            await db.SaveChangesAsync();
        }

        var replay = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "IRR", amount = sameRegisteredAmount, destination = "Wallet", reason = "همان درخواست" }, key);
        await replay.ExpectAsync(HttpStatusCode.OK, "return the old refund's current status without completing it");
        var response = await replay.JsonAsync();
        Assert.Equal(refundId, response.GetProperty("id").GetGuid());
        Assert.Equal("Requested", response.GetProperty("status").GetString());
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Loyalty].[WalletTransactions] WHERE [IdempotencyKey] = @key",
            ("@key", $"refund:{key}")));

        // A distinct key cannot claim the amount still reserved by the Requested row.
        var paid = await PaidAmountAsync(orderId);
        var overCap = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "IRR", amount = paid, destination = "Wallet", reason = "نباید از مبلغ معلق عبور کند" },
            $"refund-old-requested-cap-{Guid.NewGuid():N}");
        await overCap.ExpectAsync(HttpStatusCode.BadRequest, "keep the old Requested amount reserved");
        Assert.Equal("payment.already_refunded", await overCap.ProblemCodeAsync());

        await using var verifyScope = _fixture.Factory.Services.CreateAsyncScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var persisted = await verifyDb.Set<Refund>().AsNoTracking().SingleAsync(item => item.IdempotencyKey == key);
        Assert.Equal(RefundStatus.Requested, persisted.Status);
        Assert.Null(persisted.CompletedAt);
        Assert.Equal(createdAt, persisted.CreatedAt);
        Assert.True(persisted.CreatedAt < DateTimeOffset.UtcNow.AddHours(-24));
    }

    [Fact]
    public async Task Concurrent_refund_requests_with_the_same_key_return_one_id_and_one_credit_without_500()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var customerId = await CustomerIdAsync(customer);
        await SetWalletCurrencyAsync(customerId, "TOM");
        var amount = await Sql.ScalarAsync(
            "SELECT COALESCE(SUM([Amount]), 0) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order AND [Status] = 2",
            ("@order", orderId));
        var key = $"same-refund-concurrent-{Guid.NewGuid():N}";
        var request = new { orderId, currency = "IRR", amount, destination = "Wallet", reason = "تست هم‌زمانی کلید یکسان" };

        var responses = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ =>
            _fixture.BackOffice.PostJsonAsync("/api/payments/refunds", request, key)));

        Assert.All(responses, response => Assert.NotEqual(HttpStatusCode.InternalServerError, response.StatusCode));
        foreach (var response in responses)
            await response.ExpectAsync(HttpStatusCode.OK, "concurrent replay of the same keyed refund");
        var refundIds = await Task.WhenAll(responses.Select(async response =>
            (await response.JsonAsync()).GetProperty("id").GetGuid()));

        Assert.Single(refundIds.Distinct());
        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[Refunds] WHERE [OrderId] = @order AND [IdempotencyKey] = @key AND [Status] = 2 AND [Amount] = @amount",
            ("@order", orderId), ("@key", key), ("@amount", amount)));
        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Loyalty].[WalletTransactions] wallet INNER JOIN [Orders].[Orders] orders ON orders.[CustomerId] = wallet.[UserId] WHERE orders.[Id] = @order AND wallet.[IdempotencyKey] = @key AND wallet.[Amount] = @amount",
            ("@order", orderId), ("@key", $"refund:{key}"), ("@amount", amount / 10m)));
    }

    [Fact]
    public async Task Concurrent_new_key_on_different_orders_allows_only_the_winner_to_move_money()
    {
        await TestData.EnsureSalesAccountsAsync(_fixture.Admin);
        var (_, firstCustomer, firstOrderId, firstChannel) = await PaidBasketAsync(quantity: 1);
        var (_, secondCustomer, secondOrderId, _) = await PaidBasketAsync(quantity: 1);
        var firstCustomerId = await CustomerIdAsync(firstCustomer);
        var secondCustomerId = await CustomerIdAsync(secondCustomer);
        Assert.NotEqual(firstCustomerId, secondCustomerId);

        foreach (var customerId in new[] { firstCustomerId, secondCustomerId })
        {
            var seed = await _fixture.BackOffice.PostJsonAsync($"/api/admin/wallets/{customerId}/credit",
                new { amount = 1000m, reason = "آماده‌سازی آزمون هم‌زمانی", reference = "refund-race-seed" },
                $"refund-race-seed-{Guid.NewGuid():N}");
            await seed.ExpectAsync(HttpStatusCode.OK, "create separate test wallets");
            await SetWalletCurrencyAsync(customerId, "TOM");
        }

        var firstWalletBefore = await WalletSnapshotAsync(firstCustomerId);
        var secondWalletBefore = await WalletSnapshotAsync(secondCustomerId);
        const decimal refundAmount = 100m;
        var walletKey = $"refund-global-key-wallet-{Guid.NewGuid():N}";
        var control = new RefundConcurrencyControl();
        using var factory = new RefundConcurrencyApiFactory(control);
        using var client = factory.CreateClient();
        var backOffice = new Session(client, _fixture.BackOffice.AccessToken);

        try
        {
            var firstMarker = Guid.NewGuid().ToString("N");
            control.ExpectSecondRequest(firstMarker);
            var firstWalletRequest = SendRefundWithMarkerAsync(backOffice, firstOrderId, refundAmount, "Wallet",
                walletKey);
            await control.WalletEntered.WaitAsync(TimeSpan.FromSeconds(30));

            var secondWalletRequest = SendRefundWithMarkerAsync(backOffice, secondOrderId, refundAmount, "Wallet",
                walletKey, firstMarker);
            await control.SecondRequestArrived.WaitAsync(TimeSpan.FromSeconds(30));
            Assert.Equal(1, control.WalletRefundCalls);
            control.ReleaseWallet();

            using var firstWalletResponse = await firstWalletRequest;
            using var secondWalletResponse = await secondWalletRequest;
            await firstWalletResponse.ExpectAsync(HttpStatusCode.OK, "complete the first wallet refund");
            await secondWalletResponse.ExpectAsync(HttpStatusCode.Conflict, "reject the other order's reused key");
            Assert.Equal("idempotency.key_reused", await secondWalletResponse.ProblemCodeAsync());
            Assert.Equal(1, control.WalletRefundCalls);

            Guid walletRefundId;
            await using (var verifyScope = factory.Services.CreateAsyncScope())
            {
                var payments = verifyScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
                var refundRows = await payments.Set<Refund>().AsNoTracking()
                    .Where(item => item.IdempotencyKey == walletKey).ToListAsync();
                var refund = Assert.Single(refundRows);
                Assert.Equal(firstOrderId, refund.OrderId);
                Assert.Equal(refundAmount, refund.Amount);
                Assert.Equal(RefundStatus.Succeeded, refund.Status);
                walletRefundId = refund.Id.Value;
            }
            var walletResponseBody = await secondWalletResponse.Content.ReadAsStringAsync();
            Assert.DoesNotContain(walletRefundId.ToString(), walletResponseBody, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(firstOrderId.ToString(), walletResponseBody, StringComparison.OrdinalIgnoreCase);

            var movement = await WalletMovementAsync($"refund:{walletKey}");
            Assert.Equal(firstCustomerId, movement.UserId);
            var expectedWalletCredit = refundAmount / 10m;
            Assert.Equal(expectedWalletCredit, movement.Amount);
            Assert.Equal(WalletTransactionKind.Refund, movement.Kind);
            Assert.Equal($"refund:{walletKey}", movement.Reference);
            Assert.Equal(firstWalletBefore.Balance + expectedWalletCredit, (await WalletSnapshotAsync(firstCustomerId)).Balance);
            Assert.Equal(firstWalletBefore.Count + 1, (await WalletSnapshotAsync(firstCustomerId)).Count);
            Assert.Equal(secondWalletBefore, await WalletSnapshotAsync(secondCustomerId));
            Assert.Equal(1L, await WalletMovementCountAsync($"refund:{walletKey}"));

            // A shared owner wallet does not make a different order a replay of the first order.
            var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
            var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse,
                location, 1_500_000m, stock: 10m);
            var delivery = await TestData.CreateDeliveryAsync(_fixture.BackOffice, "تهران");
            var (placed, sameOwnerOrderId) = await TestData.PlaceOrderAsync(firstCustomer, product, 1m,
                delivery.ZoneId, delivery.MethodId);
            await placed.ExpectAsync(HttpStatusCode.Created, "place a second order for the same wallet owner");
            var (token, signature) = await TestData.StartPaymentAsync(firstCustomer, sameOwnerOrderId, firstChannel);
            await (await TestData.ConfirmPaymentAsync(firstCustomer, token, signature))
                .ExpectAsync(HttpStatusCode.OK, "pay the second order for the same wallet owner");
            var sameOwnerConflict = await SendRefundWithMarkerAsync(backOffice, sameOwnerOrderId, refundAmount,
                "Wallet", walletKey);
            using (sameOwnerConflict)
            {
                await sameOwnerConflict.ExpectAsync(HttpStatusCode.Conflict,
                    "reject a second order even when it belongs to the same wallet owner");
                Assert.Equal("idempotency.key_reused", await sameOwnerConflict.ProblemCodeAsync());
            }
            Assert.Equal(firstWalletBefore.Count + 1, (await WalletSnapshotAsync(firstCustomerId)).Count);

            // Repeat the cross-order race through Gateway with a local counting double, never a real PSP.
            var gatewayKey = $"refund-global-key-gateway-{Guid.NewGuid():N}";
            var gatewayMarker = Guid.NewGuid().ToString("N");
            control.ExpectSecondRequest(gatewayMarker);
            var firstGatewayRequest = SendRefundWithMarkerAsync(backOffice, firstOrderId, refundAmount, "Gateway",
                gatewayKey);
            var gatewayStarted = await Task.WhenAny(control.GatewayEntered, firstGatewayRequest);
            if (gatewayStarted != control.GatewayEntered)
            {
                using var earlyResponse = await firstGatewayRequest;
                Assert.Fail($"Gateway action did not start; refund endpoint returned {(int)earlyResponse.StatusCode}: "
                    + await earlyResponse.Content.ReadAsStringAsync());
            }
            await control.GatewayEntered.WaitAsync(TimeSpan.FromSeconds(30));
            var secondGatewayRequest = SendRefundWithMarkerAsync(backOffice, secondOrderId, refundAmount, "Gateway",
                gatewayKey, gatewayMarker);
            await control.SecondRequestArrived.WaitAsync(TimeSpan.FromSeconds(30));
            Assert.Equal(1, control.GatewayRefundCalls);
            control.ReleaseGateway();

            using var firstGatewayResponse = await firstGatewayRequest;
            using var secondGatewayResponse = await secondGatewayRequest;
            await firstGatewayResponse.ExpectAsync(HttpStatusCode.OK, "complete the first gateway refund");
            await secondGatewayResponse.ExpectAsync(HttpStatusCode.Conflict, "reject the other gateway refund");
            Assert.Equal("idempotency.key_reused", await secondGatewayResponse.ProblemCodeAsync());
            Assert.Equal(1, control.GatewayRefundCalls);
            await using var gatewayVerifyScope = factory.Services.CreateAsyncScope();
            var gatewayPayments = gatewayVerifyScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var gatewayRefunds = await gatewayPayments.Set<Refund>().AsNoTracking()
                .Where(item => item.IdempotencyKey == gatewayKey).ToListAsync();
            var gatewayRefund = Assert.Single(gatewayRefunds);
            Assert.Equal(firstOrderId, gatewayRefund.OrderId);
            Assert.Equal(RefundStatus.Succeeded, gatewayRefund.Status);
            Assert.Equal(0L, await WalletMovementCountAsync($"refund:{gatewayKey}"));
        }
        finally
        {
            control.ReleaseWallet();
            control.ReleaseGateway();
        }
    }

    [Fact]
    public async Task An_active_requested_refund_reserves_its_cap_and_blocks_a_second_refund_on_the_same_payment()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var profile = await customer.GetAsync("/api/auth/me");
        await profile.ExpectAsync(HttpStatusCode.OK, "read the customer profile for wallet setup");
        var customerId = (await profile.JsonAsync()).GetProperty("id").GetGuid();
        var walletSeedKey = $"refund-cap-wallet-{Guid.NewGuid():N}";
        var seededWallet = await _fixture.BackOffice.PostJsonAsync($"/api/admin/wallets/{customerId}/credit",
            new { amount = 1m, reason = "آماده‌سازی کیف پول تست", reference = "refund-cap-test" }, walletSeedKey);
        await seededWallet.ExpectAsync(HttpStatusCode.OK, "ensure the customer has a wallet");
        await SetWalletCurrencyAsync(customerId, "TOM");

        var paid = await Sql.ScalarAsync(
            "SELECT COALESCE(SUM([Amount]), 0) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order AND [Status] = 2",
            ("@order", orderId));
        Assert.True(paid > 0, "the fixture order must have a settled payment");
        var pendingAmount = decimal.Round(paid * 0.40m, 2, MidpointRounding.AwayFromZero);
        var overCapAmount = decimal.Round(paid * 0.61m, 2, MidpointRounding.AwayFromZero);
        var remainingCap = paid - pendingAmount;
        var pendingKey = $"refund-cap-pending-{Guid.NewGuid():N}";

        await using (var seedScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var db = seedScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var payment = await db.Set<PaymentTransaction>()
                .Where(item => item.OrderId == orderId && item.Status == PaymentTransactionStatus.Succeeded)
                .OrderByDescending(item => item.SettledAt)
                .FirstAsync();
            var pending = Refund.Request(orderId, payment.Id.Value, pendingAmount, payment.Currency,
                RefundDestination.Gateway, "بازپرداخت معلق fixture برای آزمون سقف", pendingKey,
                DateTimeOffset.UtcNow);
            db.Set<Refund>().Add(pending);
            await db.SaveChangesAsync();
        }

        // Read through a new DbContext so the cap setup is verified from persisted SQL state.
        await using (var verifyScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var db = verifyScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var persistedPending = await db.Set<Refund>().AsNoTracking()
                .SingleAsync(item => item.IdempotencyKey == pendingKey);
            Assert.Equal(RefundStatus.Requested, persistedPending.Status);
            Assert.Equal(pendingAmount, persistedPending.Amount);
        }

        var rejectedKey = $"refund-cap-over-{Guid.NewGuid():N}";
        var rejected = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "IRR", amount = overCapAmount, destination = "Wallet", reason = "بیش از سقف باقی‌مانده" },
            rejectedKey);
        await rejected.ExpectAsync(HttpStatusCode.BadRequest, "reject a refund above the remaining cap");
        Assert.Equal("payment.already_refunded", await rejected.ProblemCodeAsync());
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[Refunds] WHERE [OrderId] = @order AND [IdempotencyKey] = @key",
            ("@order", orderId), ("@key", rejectedKey)));
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Loyalty].[WalletTransactions] WHERE [IdempotencyKey] = @key",
            ("@key", $"refund:{rejectedKey}")));

        var acceptedKey = $"refund-cap-exact-{Guid.NewGuid():N}";
        var accepted = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "IRR", amount = remainingCap, destination = "Wallet", reason = "برابر با سقف باقی‌مانده" },
            acceptedKey);
        await accepted.ExpectAsync(HttpStatusCode.BadRequest,
            "block a second refund while one is active on the same payment");
        Assert.Equal("payment.refund_in_progress", await accepted.ProblemCodeAsync());
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[Refunds] WHERE [OrderId] = @order AND [IdempotencyKey] = @key",
            ("@order", orderId), ("@key", acceptedKey)));
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Loyalty].[WalletTransactions] WHERE [IdempotencyKey] = @key",
            ("@key", $"refund:{acceptedKey}")));

        await using var finalScope = _fixture.Factory.Services.CreateAsyncScope();
        var finalDb = finalScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var stillPending = await finalDb.Set<Refund>().AsNoTracking()
            .SingleAsync(item => item.IdempotencyKey == pendingKey);
        Assert.Equal(RefundStatus.Requested, stillPending.Status);
        Assert.Equal(pendingAmount, stillPending.Amount);
    }

    [Fact]
    public async Task Exact_unproven_wallet_movement_keeps_new_refund_pending_and_reserves_the_cap()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var customerId = await CustomerIdAsync(customer);
        var amount = await PaidAmountAsync(orderId);
        var refundKey = $"wallet-ledger-match-{Guid.NewGuid():N}";
        var walletKey = $"refund:{refundKey}";
        var seeded = await CreditWalletAsync(customerId, amount, walletKey, walletKey);
        Assert.True(seeded.Succeeded);

        // Payments must not have a row for this key; the request below must reach Loyalty's ledger check.
        await using (var paymentsScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var db = paymentsScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            Assert.False(await db.Set<Refund>().AsNoTracking().AnyAsync(item => item.IdempotencyKey == refundKey));
        }
        var before = await WalletSnapshotAsync(customerId);

        var response = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "IRR", amount, destination = "Wallet", reason = "تطبیق گردش قبلی" }, refundKey);
        await response.ExpectAsync(HttpStatusCode.OK, "keep an unproven prior wallet movement pending");
        var responseBody = await response.Content.ReadAsStringAsync();
        var refundId = (await response.JsonAsync()).GetProperty("id").GetGuid();
        Assert.Equal("Requested", (await response.JsonAsync()).GetProperty("status").GetString());
        Assert.DoesNotContain(walletKey, responseBody, StringComparison.Ordinal);

        var after = await WalletSnapshotAsync(customerId);
        Assert.Equal(before, after);
        var movement = await WalletMovementAsync(walletKey);
        Assert.Equal(1L, await WalletMovementCountAsync(walletKey));
        Assert.Equal(customerId, movement.UserId);
        Assert.Equal(amount, movement.Amount);
        Assert.Equal(WalletTransactionKind.Refund, movement.Kind);
        Assert.Equal(walletKey, movement.Reference);
        Assert.DoesNotContain(movement.Id.ToString(), responseBody, StringComparison.OrdinalIgnoreCase);

        await using var verifyScope = _fixture.Factory.Services.CreateAsyncScope();
        var paymentDb = verifyScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var refund = await paymentDb.Set<Refund>().AsNoTracking().SingleAsync(item => item.IdempotencyKey == refundKey);
        Assert.Equal(refundId, refund.Id.Value);
        Assert.Equal(RefundStatus.Requested, refund.Status);
        Assert.Null(refund.CompletedAt);
        Assert.Equal(amount, refund.Amount);
        Assert.False(string.IsNullOrWhiteSpace(refund.FailureReason));

        var replay = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "IRR", amount, destination = "Wallet", reason = "تکرار بازپرداخت معلق" }, refundKey);
        await replay.ExpectAsync(HttpStatusCode.OK, "return the persisted pending refund read-only");
        Assert.Equal(refundId, (await replay.JsonAsync()).GetProperty("id").GetGuid());
        Assert.Equal("Requested", (await replay.JsonAsync()).GetProperty("status").GetString());
        Assert.Equal(before, await WalletSnapshotAsync(customerId));
        Assert.Equal(1L, await WalletMovementCountAsync(walletKey));

        var overCap = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "IRR", amount, destination = "Wallet", reason = "بررسی رزرو سقف" },
            $"wallet-ledger-match-cap-{Guid.NewGuid():N}");
        await overCap.ExpectAsync(HttpStatusCode.BadRequest, "keep the unresolved amount reserved");
        Assert.Equal("payment.already_refunded", await overCap.ProblemCodeAsync());
    }

    [Fact]
    public async Task Refund_stays_requested_when_two_wallets_have_the_same_refund_key()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var customerId = await CustomerIdAsync(customer);
        var otherCustomer = await TestData.RegisterCustomerAsync(_fixture);
        var otherCustomerId = await CustomerIdAsync(otherCustomer);
        const decimal refundAmount = 1m;
        var refundKey = $"ambiguous-refund-{Guid.NewGuid():N}";
        var walletKey = $"refund:{refundKey}";

        // Seed one exact matching refund movement and one same-key refund credit owned by another wallet.
        var matching = await CreditRefundWalletAsync(customerId, refundAmount, walletKey, walletKey);
        var conflicting = await CreditWalletAsync(otherCustomerId, 2m, walletKey, walletKey);
        Assert.True(matching.Succeeded);
        Assert.True(conflicting.Succeeded);
        var beforeCustomer = await WalletSnapshotAsync(customerId);
        var beforeOtherCustomer = await WalletSnapshotAsync(otherCustomerId);
        var beforeMovements = await WalletMovementStatesAsync(walletKey);
        Assert.Equal(2, beforeMovements.Count);
        Assert.Contains(beforeMovements, movement => movement.UserId == customerId &&
            movement.Amount == refundAmount && movement.Kind == WalletTransactionKind.Refund &&
            movement.Reference == walletKey && movement.IdempotencyKey == walletKey);
        var otherMovement = Assert.Single(beforeMovements, movement => movement.UserId == otherCustomerId);

        await using (var paymentsScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var payments = paymentsScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            Assert.False(await payments.Set<Refund>().AsNoTracking().AnyAsync(item => item.IdempotencyKey == refundKey));
        }

        var response = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "IRR", amount = refundAmount, destination = "Wallet", reason = "گردش هم‌کلید مبهم" }, refundKey);
        await response.ExpectAsync(HttpStatusCode.OK, "retain an ambiguous wallet reconciliation as pending");
        var responseBody = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(otherCustomerId.ToString(), responseBody, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(otherMovement.Id.ToString(), responseBody, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Requested", (await response.JsonAsync()).GetProperty("status").GetString());

        await using (var verifyScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var payments = verifyScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var refund = await payments.Set<Refund>().AsNoTracking().SingleAsync(item => item.IdempotencyKey == refundKey);
            Assert.Equal(orderId, refund.OrderId);
            Assert.Equal(refundAmount, refund.Amount);
            Assert.Equal(RefundStatus.Requested, refund.Status);
            Assert.Null(refund.CompletedAt);
            Assert.False(string.IsNullOrWhiteSpace(refund.FailureReason));
        }

        Assert.Equal(beforeCustomer, await WalletSnapshotAsync(customerId));
        Assert.Equal(beforeOtherCustomer, await WalletSnapshotAsync(otherCustomerId));
        Assert.Equal(beforeMovements, await WalletMovementStatesAsync(walletKey));
        Assert.Equal(2L, await WalletMovementCountAsync(walletKey));
    }

    [Theory]
    [InlineData("amount")]
    [InlineData("kind")]
    [InlineData("reference")]
    [InlineData("owner")]
    public async Task Refund_with_a_conflicting_wallet_movement_stays_pending_and_reserves_the_cap(string mismatch)
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var customerId = await CustomerIdAsync(customer);
        var amount = await PaidAmountAsync(orderId);
        var refundKey = $"wallet-ledger-{mismatch}-{Guid.NewGuid():N}";
        var walletKey = $"refund:{refundKey}";
        Guid? wrongOwnerId = null;

        if (mismatch == "owner")
        {
            var otherCustomer = await TestData.RegisterCustomerAsync(_fixture);
            wrongOwnerId = await CustomerIdAsync(otherCustomer);
            var seeded = await CreditWalletAsync(wrongOwnerId.Value, amount, walletKey, walletKey);
            Assert.True(seeded.Succeeded);
        }
        else if (mismatch == "kind")
        {
            var manual = await _fixture.BackOffice.PostJsonAsync($"/api/admin/wallets/{customerId}/credit",
                new { amount, reason = "گردش قبلی برای آزمون نوع", reference = walletKey }, walletKey);
            await manual.ExpectAsync(HttpStatusCode.OK, "seed a same-key manual credit");
        }
        else
        {
            var seededAmount = mismatch == "amount" ? amount + 1m : amount;
            var seededReference = mismatch == "reference" ? $"other:{walletKey}" : walletKey;
            var seeded = await CreditWalletAsync(customerId, seededAmount, seededReference, walletKey);
            Assert.True(seeded.Succeeded);
        }

        await using (var paymentsScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var db = paymentsScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            Assert.False(await db.Set<Refund>().AsNoTracking().AnyAsync(item => item.IdempotencyKey == refundKey));
        }
        var before = await WalletSnapshotAsync(customerId);
        var wrongOwnerBefore = wrongOwnerId is { } otherId ? await WalletSnapshotAsync(otherId) : null;

        var response = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "IRR", amount, destination = "Wallet", reason = "تست گردش متعارض" }, refundKey);
        await response.ExpectAsync(HttpStatusCode.OK, "retain the conflicting refund as pending");
        Assert.Equal("Requested", (await response.JsonAsync()).GetProperty("status").GetString());

        await using (var verifyScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var db = verifyScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var refund = await db.Set<Refund>().AsNoTracking().SingleAsync(item => item.IdempotencyKey == refundKey);
            Assert.Equal(RefundStatus.Requested, refund.Status);
            Assert.Null(refund.CompletedAt);
            Assert.Null(refund.Reference);
            Assert.False(string.IsNullOrWhiteSpace(refund.FailureReason));
        }
        Assert.Equal(before, await WalletSnapshotAsync(customerId));
        if (wrongOwnerId is { } ownerId)
            Assert.Equal(wrongOwnerBefore, await WalletSnapshotAsync(ownerId));
        Assert.Equal(1L, await WalletMovementCountAsync(walletKey));

        // The unresolved Requested row still consumes the full paid amount; another key cannot reuse the cap.
        var second = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "IRR", amount, destination = "Wallet", reason = "تست رزرو سقف" },
            $"wallet-ledger-cap-{Guid.NewGuid():N}");
        await second.ExpectAsync(HttpStatusCode.BadRequest, "keep the pending refund reserved against the paid cap");
        Assert.Equal("payment.already_refunded", await second.ProblemCodeAsync());
    }

    [Fact]
    public async Task Refund_without_a_previous_wallet_movement_creates_one_exact_credit()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var customerId = await CustomerIdAsync(customer);
        await SetWalletCurrencyAsync(customerId, "TOM");
        var amount = await PaidAmountAsync(orderId);
        var refundKey = $"wallet-ledger-fresh-{Guid.NewGuid():N}";
        var walletKey = $"refund:{refundKey}";
        var before = await WalletSnapshotAsync(customerId);
        Assert.Equal(0, before.Count);

        var response = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "IRR", amount, destination = "Wallet", reason = "اعتبار تازه کیف پول" }, refundKey);
        await response.ExpectAsync(HttpStatusCode.OK, "create a new refund wallet credit");
        Assert.Equal("Succeeded", (await response.JsonAsync()).GetProperty("status").GetString());

        var after = await WalletSnapshotAsync(customerId);
        Assert.Equal(1, after.Count);
        var expectedWalletCredit = amount / 10m;
        Assert.Equal((before.Balance ?? 0m) + expectedWalletCredit, after.Balance);
        var movement = await WalletMovementAsync(walletKey);
        Assert.Equal(customerId, movement.UserId);
        Assert.Equal(expectedWalletCredit, movement.Amount);
        Assert.Equal(WalletTransactionKind.Refund, movement.Kind);
        Assert.Equal(walletKey, movement.Reference);
    }

    [Fact]
    public async Task Refund_endpoint_supports_121_122_and_128_character_keys_and_replays_the_longest_once()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var customerId = await CustomerIdAsync(customer);
        await SetWalletCurrencyAsync(customerId, "TOM");
        var amount = await PaidAmountAsync(orderId);
        Assert.True(amount > 6m);
        var before = await WalletSnapshotAsync(customerId);

        foreach (var length in new[] { 121, 122, 128 })
        {
            var key = new string((char)('a' + length % 20), length);
            var refundAmount = 1m;
            var response = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
                new { orderId, currency = "IRR", amount = refundAmount, destination = "Wallet", reason = "آزمون طول کلید" }, key);
            await response.ExpectAsync(HttpStatusCode.OK, $"accept a {length}-character refund key");
            var refundId = (await response.JsonAsync()).GetProperty("id").GetGuid();

            await using (var scope = _fixture.Factory.Services.CreateAsyncScope())
            {
                var payments = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
                var loyalty = scope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
                var refund = await payments.Set<Refund>().AsNoTracking().SingleAsync(item => item.IdempotencyKey == key);
                Assert.Equal(refundId, refund.Id.Value);
                var movementKey = $"refund:{key}";
                var movement = await loyalty.Set<WalletTransaction>().AsNoTracking()
                    .SingleAsync(item => item.IdempotencyKey == movementKey);
                Assert.Equal(orderId, refund.OrderId);
                Assert.Equal(refundAmount, refund.Amount);
                Assert.Equal(RefundStatus.Succeeded, refund.Status);
                Assert.Equal(customerId, movement.UserId);
                Assert.Equal(refundAmount / 10m, movement.Amount);
                Assert.Equal(WalletTransactionKind.Refund, movement.Kind);
                Assert.Equal(movementKey, movement.Reference);
                Assert.Equal(movementKey, movement.IdempotencyKey);

                if (length == 128)
                {
                    var replay = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
                        new { orderId, currency = "IRR", amount = refundAmount, destination = "Wallet", reason = "تکرار کلید بلند" }, key);
                    await replay.ExpectAsync(HttpStatusCode.OK, "replay the 128-character refund key");
                    Assert.Equal(refundId, (await replay.JsonAsync()).GetProperty("id").GetGuid());
                    Assert.Equal(1L, await loyalty.Set<WalletTransaction>().AsNoTracking()
                        .LongCountAsync(item => item.IdempotencyKey == movementKey));
                }
            }
        }

        var after = await WalletSnapshotAsync(customerId);
        Assert.Equal((before.Balance ?? 0m) + 0.3m, after.Balance);
        Assert.Equal(before.Count + 3, after.Count);
    }

    [Fact]
    public async Task Refunds_with_128_character_keys_differing_only_at_the_last_character_create_distinct_movements()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var customerId = await CustomerIdAsync(customer);
        await SetWalletCurrencyAsync(customerId, "TOM");
        var paid = await PaidAmountAsync(orderId);
        Assert.True(paid > 3m);
        var firstKey = new string('k', 127) + "A";
        var secondKey = new string('k', 127) + "B";

        foreach (var (key, refundAmount) in new[] { (firstKey, 1m), (secondKey, 2m) })
        {
            var response = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
                new { orderId, currency = "IRR", amount = refundAmount, destination = "Wallet", reason = "کلیدهای مجزا" }, key);
            await response.ExpectAsync(HttpStatusCode.OK, "accept distinct 128-character refund keys");
        }

        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
        var first = await db.Set<WalletTransaction>().AsNoTracking()
            .SingleAsync(item => item.IdempotencyKey == $"refund:{firstKey}");
        var second = await db.Set<WalletTransaction>().AsNoTracking()
            .SingleAsync(item => item.IdempotencyKey == $"refund:{secondKey}");
        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(customerId, first.UserId);
        Assert.Equal(customerId, second.UserId);
        Assert.Equal(0.1m, first.Amount);
        Assert.Equal(0.2m, second.Amount);
        Assert.Equal($"refund:{firstKey}", first.Reference);
        Assert.Equal($"refund:{secondKey}", second.Reference);
    }

    [Fact]
    public async Task Refund_and_general_wallet_credit_reject_keys_longer_than_128_before_moving_money()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var customerId = await CustomerIdAsync(customer);
        var longKey = new string('x', 129);

        var refund = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "IRR", amount = 1m, destination = "Wallet", reason = "کلید خارج از حد" }, longKey);
        await refund.ExpectAsync(HttpStatusCode.BadRequest, "reject a 129-character Payments key");
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[Refunds] WHERE [OrderId] = @order AND [IdempotencyKey] = @key",
            ("@order", orderId), ("@key", longKey)));
        Assert.Equal(0L, await WalletMovementCountAsync($"refund:{longKey}"));

        var walletCredit = await _fixture.BackOffice.PostJsonAsync($"/api/admin/wallets/{customerId}/credit",
            new { amount = 1m, reason = "آزمون سقف عملیات عمومی", reference = "test" }, longKey);
        await walletCredit.ExpectAsync(HttpStatusCode.BadRequest, "keep general wallet key limit at 128");
        Assert.Equal(0L, await WalletMovementCountAsync(longKey));
    }

    [Fact]
    public async Task Existing_refund_prefixed_128_character_movement_does_not_prove_a_new_refund()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var customerId = await CustomerIdAsync(customer);
        var refundAmount = 1m;
        var externalKey = new string('r', 128);
        var walletKey = $"refund:{externalKey}";
        var seeded = await CreditRefundWalletAsync(customerId, refundAmount, walletKey, walletKey);
        Assert.True(seeded.Succeeded);
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[Refunds] WHERE [IdempotencyKey] = @key", ("@key", externalKey)));
        var before = await WalletSnapshotAsync(customerId);

        var response = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, currency = "IRR", amount = refundAmount, destination = "Wallet", reason = "تطبیق گردش قدیمی" }, externalKey);
        await response.ExpectAsync(HttpStatusCode.OK, "keep an old prefixed movement unverified");
        Assert.Equal("Requested", (await response.JsonAsync()).GetProperty("status").GetString());
        Assert.Equal(before, await WalletSnapshotAsync(customerId));
        Assert.Equal(1L, await WalletMovementCountAsync(walletKey));

        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var payments = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var persistedRefund = await payments.Set<Refund>().AsNoTracking()
            .SingleAsync(item => item.IdempotencyKey == externalKey);
        Assert.Equal(RefundStatus.Requested, persistedRefund.Status);
        Assert.Null(persistedRefund.CompletedAt);
    }

    private static async Task InstallPaymentSuccessFailureTriggerAsync(string trigger, Guid paymentId)
    {
        // Test-only persistence seam: Orders commits through its own context first; this trigger
        // deterministically rejects the subsequent Payments status write and rolls back its unit.
        await Sql.StatementAsync($"""
            CREATE TRIGGER [Payments].[{trigger}]
            ON [Payments].[PaymentTransactions]
            AFTER UPDATE
            AS
            BEGIN
                IF EXISTS
                (
                    SELECT 1
                    FROM inserted AS currentPayment
                    INNER JOIN deleted AS previousPayment ON previousPayment.[Id] = currentPayment.[Id]
                    WHERE currentPayment.[Id] = '{paymentId:D}'
                      AND previousPayment.[Status] = 1
                      AND currentPayment.[Status] = 2
                )
                    THROW 51079, 'integration test rejects payment persistence after order settlement', 1;
            END;
            """);
    }

    private static async Task SeedPaidOrderWithoutPaymentAttributionAsync(Guid orderId)
    {
        // Synthetic legacy fixture: the order is Paid, but its only settlement timeline actor is
        // generic and carries no payment attempt reference.
        await Sql.StatementAsync("""
            SET NOCOUNT ON;
            UPDATE [Orders].[Orders]
            SET [Status] = 7, [StatusChangedAt] = SYSDATETIMEOFFSET()
            WHERE [Id] = @order AND [Status] = 2;
            IF @@ROWCOUNT <> 1 THROW 51080, 'test order was not awaiting payment', 1;

            INSERT INTO [Orders].[OrderTimeline]
                ([Id], [OrderId], [Kind], [FromStatus], [ToStatus], [Actor], [Note], [OccurredAt])
            VALUES
                (NEWID(), @order, 2, 2, 7, N'system', NULL, SYSDATETIMEOFFSET());
            """,
            ("@order", orderId));
    }

    private static Task RemovePaymentFailureTriggerAsync(string trigger) =>
        Sql.StatementAsync($"DROP TRIGGER [Payments].[{trigger}];");

    private async Task<SettlementCutSnapshot> ReadSettlementCutAsync(Guid orderId, Guid paymentId, string token)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var orderReader = scope.ServiceProvider.GetRequiredService<OnlineShop.Shared.Contracts.IOrderPaymentReader>();
        var order = await orderReader.GetAsync(orderId, null);
        var payments = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var payment = await payments.Set<PaymentTransaction>().AsNoTracking()
            .SingleAsync(item => item.Id == OnlineShop.Services.Payments.Domain.Transactions.StronglyTypeds
                .PaymentTransactionId.From(paymentId));
        var refundRows = await payments.Set<Refund>().AsNoTracking()
            .LongCountAsync(item => item.PaymentTransactionId == paymentId);
        var timelineRows = await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Orders].[OrderTimeline] WHERE [OrderId] = @order AND [Kind] = 2 AND [ToStatus] = 7",
            ("@order", orderId));
        var exactTokenActorRows = await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Orders].[OrderTimeline] WHERE [OrderId] = @order AND [Kind] = 2 AND [ToStatus] = 7 AND [Actor] = @actor",
            ("@order", orderId), ("@actor", $"payment:{token}"));
        return new SettlementCutSnapshot(order?.Status, order?.SettledPaymentTransactionId,
            payment.Status, timelineRows, exactTokenActorRows, refundRows);
    }

    private sealed record SettlementCutSnapshot(string? OrderStatus, Guid? SettledPaymentTransactionId,
        PaymentTransactionStatus PaymentStatus,
        long PaymentTimelineRows, long ExactTokenActorRows, long RefundRows);

    private async Task<(Guid Id, decimal Amount, string Currency)> PaymentDetailsAsync(string token)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var payments = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var payment = await payments.Set<PaymentTransaction>().AsNoTracking().SingleAsync(item => item.Token == token);
        return (payment.Id.Value, payment.Amount, payment.Currency);
    }

    private async Task<(string Token, string Signature)> CreateAdditionalAcceptedPaymentAsync(Guid orderId,
        Guid channelId, string amountSourceToken)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var payments = services.GetRequiredService<PaymentsDbContext>();
        var source = await payments.Set<PaymentTransaction>().AsNoTracking()
            .SingleAsync(item => item.Token == amountSourceToken);
        var redirect = services.GetRequiredService<IPaymentGateway>().Start(source.Amount, source.Currency);
        var query = new Uri(redirect.RedirectUrl).Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Split('=', 2))
            .ToDictionary(part => part[0], part => Uri.UnescapeDataString(part[1]));

        // Model a second gateway-accepted attempt that predates the new per-order start guard.
        // The production checkout endpoint is deliberately not used to create this fixture.
        payments.Set<PaymentTransaction>().Add(PaymentTransaction.Create(orderId,
            new PaymentChannelId(channelId), source.Amount, source.Currency, redirect.Token, DateTimeOffset.UtcNow));
        await payments.SaveChangesAsync();
        return (redirect.Token, query["sig"]);
    }

    private async Task AssertRejectedOverpaymentAsync(Guid orderId, string token, Guid paymentId, decimal amount,
        string currency, string outcome)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var payments = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var payment = await payments.Set<PaymentTransaction>().AsNoTracking()
            .SingleAsync(item => item.Id == OnlineShop.Services.Payments.Domain.Transactions.StronglyTypeds.PaymentTransactionId.From(paymentId));
        Assert.Equal(orderId, payment.OrderId);
        Assert.Equal(token, payment.Token);
        Assert.Equal(amount, payment.Amount);
        Assert.Equal(currency, payment.Currency);
        Assert.Equal(PaymentTransactionStatus.Succeeded, payment.Status);

        var rejection = await payments.Set<GatewayCallback>().AsNoTracking()
            .Where(callback => callback.Token == payment.Token && callback.Outcome == outcome)
            .OrderByDescending(callback => callback.ReceivedAt).FirstOrDefaultAsync();
        Assert.NotNull(rejection);
        Assert.Empty(await payments.Set<Refund>().AsNoTracking()
            .Where(refund => refund.OrderId == orderId && refund.PaymentTransactionId == paymentId).ToListAsync());
        Assert.Empty(await payments.Set<Refund>().AsNoTracking()
            .Where(refund => refund.OrderId == orderId && refund.IdempotencyKey == $"overpay:{token}").ToListAsync());

        var loyalty = scope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
        Assert.Equal(0, await loyalty.Set<WalletTransaction>().AsNoTracking()
            .LongCountAsync(movement => movement.IdempotencyKey == $"refund:overpay:{token}"));
    }

    private async Task AssertRejectedRecordListedAsync(Guid paymentTransactionId)
    {
        using var response = await _fixture.BackOffice.Client.GetAsync(
            "/api/payments/refund-registration-rejections?page=1&pageSize=100");
        await response.ExpectAsync(HttpStatusCode.OK, "find a rejected registration by its payment transaction");
        var body = await response.JsonAsync();
        Assert.Contains(body.GetProperty("items").EnumerateArray(),
            item => item.GetProperty("paymentTransactionId").GetGuid() == paymentTransactionId);
    }

    private async Task AssertNoRefundForKeyAsync(string key)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var payments = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        Assert.False(await payments.Set<Refund>().AsNoTracking()
            .AnyAsync(refund => refund.IdempotencyKey == key));
    }

    private async Task<(Guid ProductId, Guid CustomerId, Guid OrderId, Guid ReturnId, int PointsBalance,
        long LoyaltyMovementCount, decimal PaidLineTotal)> SeedInspectedReturnAsync(bool hasRejectedPaymentMarker,
        OnlineShop.Services.Returns.Domain.ReturnRequests.Enumerations.RefundDestination destination =
            OnlineShop.Services.Returns.Domain.ReturnRequests.Enumerations.RefundDestination.Wallet,
        decimal? approvedAmount = null)
    {
        var (productId, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        await SetPendingOrderMoneyAsync(orderId, 1_500_000m, "IRR");
        var (paymentToken, paymentSignature) = await TestData.StartPaymentAsync(customer, orderId, channel);
        using (var paid = await TestData.ConfirmPaymentAsync(customer, paymentToken, paymentSignature))
            await paid.ExpectAsync(HttpStatusCode.OK, "pay the return test order in its persisted IRR currency");
        var customerId = await CustomerIdAsync(customer);
        decimal paidLineTotal;
        decimal boughtQuantity;
        string productName;
        int pointsBalance;
        await using (var scope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var orderReader = scope.ServiceProvider.GetRequiredService<OnlineShop.Shared.Contracts.IOrderReturnReader>();
            var order = await orderReader.GetAsync(orderId, customerId);
            Assert.NotNull(order);
            var line = Assert.Single(order.Lines);
            Assert.Equal(productId, line.ProductId);
            Assert.True(line.PaidLineTotal > 0);
            paidLineTotal = line.PaidLineTotal;
            boughtQuantity = line.Quantity;
            productName = line.ProductName;

            var loyaltyService = scope.ServiceProvider.GetRequiredService<OnlineShop.Shared.Contracts.ILoyaltyService>();
            var award = await loyaltyService.EarnOnOrderAsync(customerId, Guid.NewGuid(), 1_000_000m);
            pointsBalance = award.Balance;
            Assert.True(award.Points > 0, "The return fixture must have a real line and customer points.");
        }

        Guid returnId;
        await using (var scope = _fixture.Factory.Services.CreateAsyncScope())
        {
            if (hasRejectedPaymentMarker)
            {
                var payments = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
                var payment = await payments.Set<PaymentTransaction>().AsNoTracking()
                    .SingleAsync(item => item.OrderId == orderId && item.Status == PaymentTransactionStatus.Succeeded);
                payments.Set<GatewayCallback>().Add(GatewayCallback.Record(payment.Token, "confirmed", null, "{}",
                    "overpaid:refund-not-registered", DateTimeOffset.UtcNow));
                await payments.SaveChangesAsync();
            }

            var returns = scope.ServiceProvider.GetRequiredService<ReturnsDbContext>();
            var request = ReturnRequest.Create(orderId, customerId,
                OnlineShop.Services.Returns.Domain.ReturnRequests.Enumerations.ReturnReason.Other,
                "تست مسیر مستقل مرجوعی", destination, "IRR");
            request.AddLine(productId, productName, boughtQuantity, boughtQuantity, paidLineTotal);
            request.Approve("تأیید تست مرجوعی");
            request.Inspect("آماده برای بررسی مسیر مرجوعی", approvedAmount);
            returns.Set<ReturnRequest>().Add(request);
            await returns.SaveChangesAsync();
            returnId = request.Id.Value;
        }

        return (productId, customerId, orderId, returnId, pointsBalance,
            await ReturnLoyaltyTransactionCountAsync(customerId), paidLineTotal);
    }

    private async Task<Guid> SeedInspectedReturnForOrderAsync(Guid orderId, Guid customerId, Guid productId,
        decimal paidLineTotal,
        OnlineShop.Services.Returns.Domain.ReturnRequests.Enumerations.RefundDestination destination,
        decimal approvedAmount)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var orderReader = scope.ServiceProvider.GetRequiredService<IOrderReturnReader>();
        var order = await orderReader.GetAsync(orderId, customerId);
        Assert.NotNull(order);
        var line = Assert.Single(order.Lines);
        Assert.Equal(productId, line.ProductId);
        Assert.Equal(paidLineTotal, line.PaidLineTotal);
        var request = ReturnRequest.Create(orderId, customerId,
            OnlineShop.Services.Returns.Domain.ReturnRequests.Enumerations.ReturnReason.Other,
            "تست دومین تعهد مرجوعی", destination, order.CurrencyCode);
        request.AddLine(productId, line.ProductName, line.Quantity, line.Quantity, line.PaidLineTotal);
        request.Approve("تأیید مستقل مرجوعی");
        request.Inspect("مبلغ مصوب مستقل", approvedAmount);
        var returns = scope.ServiceProvider.GetRequiredService<ReturnsDbContext>();
        returns.Set<ReturnRequest>().Add(request);
        await returns.SaveChangesAsync();
        return request.Id.Value;
    }

    private static async Task<HttpResponseMessage> SendReturnRefundAsync(Session backOffice, Guid returnId, string key,
        string? marker = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/admin/returns/{returnId}/refund")
        {
            Content = JsonContent.Create(new { note = "ثبت مستقل مسیر مرجوعی" })
        };
        request.Headers.TryAddWithoutValidation("Idempotency-Key", key);
        if (marker is not null) request.Headers.TryAddWithoutValidation("X-Refund-Test-Request", marker);
        return await backOffice.Client.SendAsync(request);
    }

    private static async Task<HttpResponseMessage> SendReturnRefundRequestAsync(Session backOffice, Guid returnId,
        string key, string? marker = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"/api/admin/returns/{returnId}/request-refund")
        {
            Content = JsonContent.Create(new { })
        };
        request.Headers.TryAddWithoutValidation("Idempotency-Key", key);
        if (marker is not null) request.Headers.TryAddWithoutValidation("X-Refund-Test-Request", marker);
        return await backOffice.Client.SendAsync(request);
    }

    private async Task<IReadOnlyList<Refund>> RefundsForOrderAsync(Guid orderId)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        return await db.Set<Refund>().AsNoTracking().Where(item => item.OrderId == orderId).ToListAsync();
    }

    private async Task<long> WalletRefundMovementCountAsync(Guid customerId, string key)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
        return await db.Set<WalletTransaction>().AsNoTracking()
            .LongCountAsync(item => item.UserId == customerId && item.IdempotencyKey == key);
    }

    private static async Task<ReturnRefundEvidence?> ReturnRefundEvidenceAsync(
        RefundConcurrencyApiFactory factory, Guid returnRequestId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IReturnRefundEvidenceReader>()
            .FindAsync(returnRequestId);
    }

    private async Task<OnlineShop.Services.Returns.Domain.ReturnRequests.ReturnRequest> ReturnSnapshotAsync(Guid returnId)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReturnsDbContext>();
        return await db.Set<OnlineShop.Services.Returns.Domain.ReturnRequests.ReturnRequest>().AsNoTracking()
            .Include(item => item.Lines)
            .SingleAsync(item => item.Id == OnlineShop.Services.Returns.Domain.ReturnRequests.StronglyTypeds.ReturnRequestId.From(returnId));
    }

    private async Task<bool> HasPaymentRefundAsync(Guid orderId)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        return await db.Set<Refund>().AsNoTracking().AnyAsync(item => item.OrderId == orderId);
    }

    private async Task<long> ReturnRestockCountAsync(Guid productId, Guid returnId)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
        var reference = $"Return {returnId:N}";
        return await db.Database.SqlQuery<long>($"""
            SELECT COUNT_BIG(*) AS [Value]
            FROM [Inventory].[StockLedgerEntries]
            WHERE [Reference] = {reference} AND [ProductId] = {productId}
            """).SingleAsync();
    }

    private async Task<(int Balance, IReadOnlyList<LoyaltyTransaction> Movements)> ReturnClawbackSnapshotAsync(
        Guid customerId, Guid returnId)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
        var account = await db.Set<LoyaltyAccount>().AsNoTracking().SingleAsync(item => item.UserId == customerId);
        var movements = await db.Set<LoyaltyTransaction>().AsNoTracking()
            .Where(item => item.UserId == customerId && item.IdempotencyKey == $"return:{returnId}")
            .ToListAsync();
        return (account.Points, movements);
    }

    private async Task<long> ReturnLoyaltyTransactionCountAsync(Guid customerId)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
        return await db.Set<LoyaltyTransaction>().AsNoTracking().LongCountAsync(item => item.UserId == customerId);
    }

    private async Task<FinancialAndAuditCounts> FinancialAndAuditCountsAsync()
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var payments = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var loyalty = scope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
        return new(
            await payments.Set<PaymentTransaction>().AsNoTracking().LongCountAsync(),
            await payments.Set<Refund>().AsNoTracking().LongCountAsync(),
            await payments.Set<GatewayCallback>().AsNoTracking().LongCountAsync(),
            await loyalty.Set<WalletTransaction>().AsNoTracking().LongCountAsync());
    }

    private sealed record FinancialAndAuditCounts(long Payments, long Refunds, long Callbacks, long WalletMovements);

    private async Task<Guid> CustomerIdAsync(Session customer)
    {
        var response = await customer.GetAsync("/api/auth/me");
        await response.ExpectAsync(HttpStatusCode.OK, "read the order customer's id");
        return (await response.JsonAsync()).GetProperty("id").GetGuid();
    }

    private static async Task<decimal> PaidAmountAsync(Guid orderId) => await Sql.ScalarAsync(
        "SELECT COALESCE(SUM([Amount]), 0) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order AND [Status] = 2",
        ("@order", orderId));

    private async Task<decimal> RefundableBalanceAsync(Guid orderId) => await Sql.ScalarAsync(
        "SELECT COALESCE((SELECT SUM([Amount]) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order AND [Status] = 2), 0) - COALESCE((SELECT SUM([Amount]) FROM [Payments].[Refunds] WHERE [OrderId] = @order AND [Status] <> 3), 0)",
        ("@order", orderId));

    private async Task<string> PaymentTokenForOrderAsync(Guid orderId)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var payments = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        return await payments.Set<PaymentTransaction>().AsNoTracking()
            .Where(item => item.OrderId == orderId && item.Status == PaymentTransactionStatus.Succeeded)
            .OrderByDescending(item => item.SettledAt).Select(item => item.Token).SingleAsync();
    }

    private async Task<string> CurrencyForLatestPaidPaymentAsync(Guid orderId)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var payments = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        return await payments.Set<PaymentTransaction>().AsNoTracking()
            .Where(item => item.OrderId == orderId && item.Status == PaymentTransactionStatus.Succeeded)
            .OrderByDescending(item => item.SettledAt)
            .Select(item => item.Currency)
            .FirstAsync();
    }

    private async Task<PaymentSnapshot> PaymentSnapshotAsync(string token)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var payments = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var payment = await payments.Set<PaymentTransaction>().AsNoTracking().SingleAsync(item => item.Token == token);
        return new PaymentSnapshot(payment.Amount, payment.Currency, payment.Status, payment.Reference,
            payment.SettledAt);
    }

    private async Task<OnlineShop.Shared.Contracts.WalletMovement> CreditWalletAsync(Guid customerId, decimal amount,
        string reference, string key)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var wallets = scope.ServiceProvider.GetRequiredService<OnlineShop.Shared.Contracts.IWalletService>();
        return await wallets.CreditAsync(customerId, amount, "گردش آماده‌سازی تست بازپرداخت", reference, key);
    }

    private async Task<OnlineShop.Shared.Contracts.WalletMovement> CreditRefundWalletAsync(Guid customerId,
        decimal amount, string reference, string key)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var wallets = scope.ServiceProvider.GetRequiredService<OnlineShop.Shared.Contracts.IWalletService>();
        return await wallets.CreditRefundAsync(customerId, amount, "TOM", "گردش قدیمی بازپرداخت", reference, key);
    }

    private async Task<WalletSnapshot> WalletSnapshotAsync(Guid customerId)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
        var wallet = await db.Set<WalletAccount>().AsNoTracking().SingleOrDefaultAsync(item => item.UserId == customerId);
        if (wallet is null) return new(null, 0, 0m, string.Empty);
        var movements = await db.Set<WalletTransaction>().AsNoTracking()
            .Where(item => item.WalletId == wallet.Id).OrderBy(item => item.Id).ToListAsync();
        return new(wallet.Balance, movements.Count, movements.Sum(item => item.Amount),
            string.Join(',', movements.Select(item => item.Id)));
    }

    private async Task<decimal> WalletBalanceAsync(Guid customerId)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
        return await db.Set<WalletAccount>().AsNoTracking()
            .Where(item => item.UserId == customerId).Select(item => (decimal?)item.Balance).SingleOrDefaultAsync() ?? 0m;
    }

    private async Task<PaymentRefundCreditEvidence?> ReadPaymentRefundCreditAsync(Guid paymentRefundId)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var reader = scope.ServiceProvider.GetRequiredService<IPaymentRefundWallet>();
        return await reader.FindAsync(paymentRefundId);
    }

    private async Task SetWalletCurrencyAsync(Guid customerId, string currency)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
        var wallet = await db.Set<WalletAccount>().AsNoTracking().SingleOrDefaultAsync(item => item.UserId == customerId);
        if (wallet is null)
        {
            db.Set<WalletAccount>().Add(WalletAccount.Open(customerId, currency, DateTimeOffset.UtcNow));
            await db.SaveChangesAsync();
            return;
        }

        Assert.Equal(1, await db.Set<WalletAccount>().Where(item => item.Id == wallet.Id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.Currency, currency)));
    }

    private async Task<WalletTransaction> WalletMovementAsync(string key)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
        return await db.Set<WalletTransaction>().AsNoTracking().SingleAsync(item => item.IdempotencyKey == key);
    }

    private async Task<Guid> SeedRequestedRefundAsync(Guid orderId, decimal amount, string currency, string key,
        Guid? recipientId = null)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var payment = await db.Set<PaymentTransaction>().AsNoTracking()
            .Where(item => item.OrderId == orderId && item.Status == PaymentTransactionStatus.Succeeded)
            .OrderByDescending(item => item.SettledAt).FirstAsync();
        var refund = Refund.Request(orderId, payment.Id.Value, amount, currency, RefundDestination.Wallet,
            "Reserved mixed-currency test fixture", key, DateTimeOffset.UtcNow, recipientId, RefundDestination.Wallet);
        db.Set<Refund>().Add(refund);
        await db.SaveChangesAsync();
        return refund.Id.Value;
    }

    private async Task<List<WalletMovementState>> WalletMovementStatesAsync(string key)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
        return await db.Set<WalletTransaction>().AsNoTracking()
            .Where(item => item.IdempotencyKey == key)
            .OrderBy(item => item.Id)
            .Select(item => new WalletMovementState(item.Id, item.WalletId, item.UserId, item.Amount, item.Kind,
                item.Reason, item.Reference, item.IdempotencyKey, item.CreatedAt))
            .ToListAsync();
    }

    private async Task<long> WalletMovementCountAsync(string key)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
        return await db.Set<WalletTransaction>().AsNoTracking().LongCountAsync(item => item.IdempotencyKey == key);
    }

    private static async Task<HttpResponseMessage> SendRefundWithMarkerAsync(Session session, Guid orderId,
        decimal amount, string destination, string key, string? marker = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/payments/refunds")
        {
            Content = JsonContent.Create(new { orderId, currency = "IRR", amount, destination, reason = "تست رقابت سراسری کلید" },
                options: new JsonSerializerOptions(JsonSerializerDefaults.Web))
        };
        request.Headers.TryAddWithoutValidation("Idempotency-Key", key);
        if (marker is not null) request.Headers.TryAddWithoutValidation("X-Refund-Test-Request", marker);
        return await session.Client.SendAsync(request);
    }

    private static Task<HttpResponseMessage> StartPaymentWithKeyAsync(Session session, Guid orderId, Guid channelId,
        string key)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/payments/checkout")
        {
            Content = JsonContent.Create(new { orderId, channelId },
                options: new JsonSerializerOptions(JsonSerializerDefaults.Web))
        };
        request.Headers.TryAddWithoutValidation("Idempotency-Key", key);
        return session.Client.SendAsync(request);
    }

    private sealed record WalletSnapshot(decimal? Balance, int Count, decimal LedgerTotal, string TransactionIds);
    private sealed record PaymentSnapshot(decimal Amount, string Currency, PaymentTransactionStatus Status,
        string? Reference, DateTimeOffset? SettledAt);
    private sealed record WalletMovementState(Guid Id, Guid WalletId, Guid UserId, decimal Amount,
        WalletTransactionKind Kind, string Reason, string Reference, string IdempotencyKey,
        DateTimeOffset CreatedAt);

    private sealed class DropFirstStartPaymentResponseHandler(HttpMessageHandler innerHandler)
        : DelegatingHandler(innerHandler)
    {
        private int _dropped;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var response = await base.SendAsync(request, cancellationToken);
            if (request.Method == HttpMethod.Post
                && request.RequestUri?.AbsolutePath == "/api/payments/checkout"
                && Interlocked.Exchange(ref _dropped, 1) == 0)
            {
                response.Dispose();
                throw new HttpRequestException("Simulated browser response loss after server completion.");
            }

            return response;
        }
    }

    [Fact]
    public async Task An_ambiguous_gateway_failure_keeps_the_start_attempt_for_review()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        Assert.Equal(2m, await Sql.ScalarAsync(
            "SELECT [Status] FROM [Orders].[Orders] WHERE [Id] = @order", ("@order", orderId)));
        using var factory = new UnavailablePaymentGatewayFactory();
        using var client = factory.CreateClient();
        var unavailableCustomer = new Session(client, customer.AccessToken);

        var response = await unavailableCustomer.PostJsonAsync("/api/payments/checkout", new { orderId, channelId = channel });

        Assert.True(response.StatusCode == HttpStatusCode.Conflict,
            $"Expected 409, got {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        var problem = await response.JsonAsync();
        Assert.Equal("payment.start_under_review", problem.GetProperty("code").GetString());
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order", ("@order", orderId)));
        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentStartAttempts] WHERE [OrderId] = @order AND [Status] = 2",
            ("@order", orderId)));
        Assert.Equal(2m, await Sql.ScalarAsync(
            "SELECT [Status] FROM [Orders].[Orders] WHERE [Id] = @order", ("@order", orderId)));
    }

    [Fact]
    public async Task A_legacy_pending_payment_without_a_start_attempt_blocks_same_channel_start()
    {
        var legacy = await CreateLegacyPendingPaymentAsync();
        await AssertLegacyPendingPaymentBlocksStartAsync(legacy, legacy.ChannelId);
    }

    [Fact]
    public async Task A_legacy_pending_payment_without_a_start_attempt_blocks_changed_channel_start()
    {
        var legacy = await CreateLegacyPendingPaymentAsync();
        var changedChannel = await TestData.CreatePaymentChannelAsync(_fixture.BackOffice);
        Assert.NotEqual(legacy.ChannelId, changedChannel);
        await AssertLegacyPendingPaymentBlocksStartAsync(legacy, changedChannel);
    }

    private async Task AssertLegacyPendingPaymentBlocksStartAsync(
        (Session Customer, Guid OrderId, Guid ChannelId, Guid PaymentId, string Token) legacy, Guid requestedChannel)
    {
        await using (var beforeScope = _fixture.Factory.Services.CreateAsyncScope())
        {
            var payments = beforeScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var transaction = await payments.Set<PaymentTransaction>().AsNoTracking()
                .SingleAsync(item => item.Id == PaymentTransactionId.From(legacy.PaymentId));
            Assert.Equal(legacy.OrderId, transaction.OrderId);
            Assert.Equal(legacy.Token, transaction.Token);
            Assert.Equal(PaymentTransactionStatus.Pending, transaction.Status);
            Assert.False(await payments.Set<PaymentStartAttempt>().AsNoTracking()
                .AnyAsync(item => item.OrderId == legacy.OrderId));
        }

        var gatewayCallsBefore = _fixture.Factory.GatewayStartCalls;
        var acceptedStartsBefore = _fixture.Factory.AcceptedGatewayStarts.Count;
        using var response = await legacy.Customer.PostJsonAsync("/api/payments/checkout",
            new { orderId = legacy.OrderId, channelId = requestedChannel });

        await response.ExpectAsync(HttpStatusCode.Conflict,
            "a legacy pending transaction without a start-attempt record must remain review-only");
        Assert.Equal("payment.start_under_review", await response.ProblemCodeAsync());
        Assert.Equal(gatewayCallsBefore, _fixture.Factory.GatewayStartCalls);
        Assert.Equal(acceptedStartsBefore, _fixture.Factory.AcceptedGatewayStarts.Count);

        await using var afterScope = _fixture.Factory.Services.CreateAsyncScope();
        var afterPayments = afterScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var persisted = await afterPayments.Set<PaymentTransaction>().AsNoTracking()
            .SingleAsync(item => item.Id == PaymentTransactionId.From(legacy.PaymentId));
        Assert.Equal(PaymentTransactionStatus.Pending, persisted.Status);
        Assert.Equal(legacy.Token, persisted.Token);
        Assert.False(await afterPayments.Set<PaymentStartAttempt>().AsNoTracking()
            .AnyAsync(item => item.OrderId == legacy.OrderId));
    }

    private async Task<(Session Customer, Guid OrderId, Guid ChannelId, Guid PaymentId, string Token)>
        CreateLegacyPendingPaymentAsync()
    {
        var (_, customer, orderId, channelId) = await PendingBasketAsync(quantity: 1);
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var orderReader = services.GetRequiredService<IOrderPaymentReader>();
        var order = await orderReader.GetAsync(orderId, null);
        Assert.NotNull(order);
        var gatewayAmount = order!.Currency switch
        {
            "TOM" => order.Amount * 10m,
            "IRR" => order.Amount,
            _ => throw new InvalidOperationException("The legacy-payment fixture needs a supported currency.")
        };
        var redirect = services.GetRequiredService<IPaymentGateway>().Start(gatewayAmount, "IRR");
        var payment = PaymentTransaction.Create(orderId, new PaymentChannelId(channelId), gatewayAmount, "IRR",
            redirect.Token, DateTimeOffset.UtcNow.AddMinutes(-5));
        var payments = services.GetRequiredService<PaymentsDbContext>();
        payments.Set<PaymentTransaction>().Add(payment);
        await payments.SaveChangesAsync();
        return (customer, orderId, channelId, payment.Id.Value, redirect.Token);
    }

    [Fact]
    public async Task Concurrent_refunds_never_refund_more_than_was_paid()
    {
        for (var run = 1; run <= 3; run++)
        {
        var (_, customer, orderId, channel) = await PaidBasketAsync(quantity: 1);
            var paid = await Sql.ScalarAsync(
                "SELECT COALESCE(SUM([Amount]), 0) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order AND [Status] = 2",
                ("@order", orderId));
            Assert.True(paid > 0, $"run {run}: the order must be paid before refunding");

            // Ten tabs, ten keys, each asking for the whole amount.
            var attempts = Enumerable.Range(0, 10).Select(_ => _fixture.BackOffice.PostJsonAsync(
                "/api/payments/refunds",
                new { orderId, currency = "IRR", amount = paid, destination = "Gateway", reason = "تست هم‌زمانی" },
                Guid.NewGuid().ToString("N"))).ToArray();
            var responses = await Task.WhenAll(attempts);

            Assert.All(responses, response => Assert.NotEqual(HttpStatusCode.InternalServerError, response.StatusCode));
            var refunded = await Sql.ScalarAsync(
                "SELECT COALESCE(SUM([Amount]), 0) FROM [Payments].[Refunds] WHERE [OrderId] = @order AND [Status] = 2",
                ("@order", orderId));
            var succeeded = responses.Count(response => response.StatusCode == HttpStatusCode.OK
                                                        || response.StatusCode == HttpStatusCode.Created);
            Assert.True(refunded <= paid,
                $"run {run}: refunded {refunded} exceeds paid {paid} ({succeeded} requests were accepted)");
            Assert.True(succeeded >= 1, $"run {run}: at least one refund must go through");
        }
    }

    private async Task<(Guid ProductId, Session Customer, Guid OrderId, Guid Channel)> PendingBasketAsync(decimal quantity)
    {
        var customer = await TestData.RegisterCustomerAsync(_fixture);
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse, location,
            1_500_000, stock: 50);
        var delivery = await TestData.CreateDeliveryAsync(_fixture.BackOffice, "تهران");
        var channel = await TestData.CreatePaymentChannelAsync(_fixture.BackOffice);

        var (placed, orderId) = await TestData.PlaceOrderAsync(customer, product, quantity, delivery.ZoneId,
            delivery.MethodId);
        await placed.ExpectAsync(HttpStatusCode.Created, "place an order awaiting payment");
        return (product, customer, orderId, channel);
    }

    private static async Task SetPendingOrderMoneyAsync(Guid orderId, decimal lineAmount, string currency)
    {
        var lines = await Sql.StatementAsync(
            "UPDATE [Orders].[OrderLines] SET [UnitPrice] = @amount, [DiscountPercent] = 0 WHERE [OrderId] = @order",
            ("@amount", lineAmount), ("@order", orderId));
        Assert.Equal(1, lines);
        Assert.Equal(1, await Sql.StatementAsync(
            "UPDATE [Orders].[Orders] SET [Currency] = @currency, [ShippingFee] = 0, [OrderDiscount] = 0 WHERE [Id] = @order",
            ("@currency", currency), ("@order", orderId)));
    }

    private static async Task SetPaymentMoneyAsync(string token, decimal amount, string currency)
    {
        Assert.Equal(1, await Sql.StatementAsync(
            "UPDATE [Payments].[PaymentTransactions] SET [Amount] = @amount, [Currency] = @currency WHERE [Token] = @token",
            ("@amount", amount), ("@currency", currency), ("@token", token)));
    }

    private async Task<(Guid ProductId, Session Customer, Guid OrderId, Guid Channel)> PaidBasketAsync(decimal quantity)
    {
        var (productId, customer, orderId, channel) = await PendingBasketAsync(quantity);
        var (token, signature) = await TestData.StartPaymentAsync(customer, orderId, channel);
        var confirmed = await TestData.ConfirmPaymentAsync(customer, token, signature);
        await confirmed.ExpectAsync(HttpStatusCode.OK, $"pay order {orderId}");
        return (productId, customer, orderId, channel);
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

    private sealed class ConcurrentReturnRefundEvidenceReader(ReturnRefundEvidence evidence, int expectedReaders)
        : IReturnRefundEvidenceReader
    {
        private readonly TaskCompletionSource _bothReadsStarted =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _readerCount;

        public Task BothReadsStarted => _bothReadsStarted.Task;
        public void Release() => _release.TrySetResult();

        public async Task<ReturnRefundEvidence?> FindAsync(Guid returnRequestId,
            CancellationToken cancellationToken = default)
        {
            if (Interlocked.Increment(ref _readerCount) == expectedReaders)
                _bothReadsStarted.TrySetResult();
            await _release.Task.WaitAsync(TimeSpan.FromSeconds(30), cancellationToken);
            return evidence.ReturnRequestId == returnRequestId ? evidence : null;
        }
    }
}
