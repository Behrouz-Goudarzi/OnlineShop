using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.Loyalty.Domain.Wallets;
using OnlineShop.Services.Loyalty.Domain.Wallets.Enumerations;
using OnlineShop.Services.Loyalty.Persistence;
using OnlineShop.Services.Payments.Domain.Refunds;
using OnlineShop.Services.Payments.Domain.Refunds.Enumerations;
using OnlineShop.Services.Payments.Domain.Transactions;
using OnlineShop.Services.Payments.Domain.Transactions.Enumerations;
using OnlineShop.Services.Payments.Persistence;
using OnlineShop.Integration.Tests.Infrastructure;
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
    public async Task A_second_payment_for_the_same_order_is_refunded_to_the_wallet()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);

        var first = await TestData.StartPaymentAsync(customer, orderId, channel);
        // The buyer double-clicks: the storefront opens a second payment before the first callback lands.
        var second = await TestData.StartPaymentAsync(customer, orderId, channel);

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
            ("@refundAmount", secondPaymentAmount));
        Assert.True(secondPaymentAmount > 0, "the second payment must be settled for this order");
        Assert.Equal(secondPaymentAmount, refunded);
        Assert.Equal(1L, creditedWalletMovements);
    }

    [Fact]
    public async Task Repeating_a_refund_sequentially_with_the_same_key_returns_one_refund_and_one_credit()
    {
        var (_, _, orderId, _) = await PaidBasketAsync(quantity: 1);
        var amount = await Sql.ScalarAsync(
            "SELECT COALESCE(SUM([Amount]), 0) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order AND [Status] = 2",
            ("@order", orderId));
        var key = $"same-refund-sequential-{Guid.NewGuid():N}";
        var request = new { orderId, amount, destination = "Wallet", reason = "تست تکرار ترتیبی" };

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
            ("@order", orderId), ("@key", $"refund:{key}"), ("@amount", amount)));
    }

    [Fact]
    public async Task Concurrent_refund_requests_with_the_same_key_return_one_id_and_one_credit_without_500()
    {
        var (_, _, orderId, _) = await PaidBasketAsync(quantity: 1);
        var amount = await Sql.ScalarAsync(
            "SELECT COALESCE(SUM([Amount]), 0) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order AND [Status] = 2",
            ("@order", orderId));
        var key = $"same-refund-concurrent-{Guid.NewGuid():N}";
        var request = new { orderId, amount, destination = "Wallet", reason = "تست هم‌زمانی کلید یکسان" };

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
            ("@order", orderId), ("@key", $"refund:{key}"), ("@amount", amount)));
    }

    [Fact]
    public async Task Requested_refund_reserves_exactly_its_amount_from_the_refundable_cap()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var profile = await customer.GetAsync("/api/auth/me");
        await profile.ExpectAsync(HttpStatusCode.OK, "read the customer profile for wallet setup");
        var customerId = (await profile.JsonAsync()).GetProperty("id").GetGuid();
        var walletSeedKey = $"refund-cap-wallet-{Guid.NewGuid():N}";
        var seededWallet = await _fixture.BackOffice.PostJsonAsync($"/api/admin/wallets/{customerId}/credit",
            new { amount = 1m, reason = "آماده‌سازی کیف پول تست", reference = "refund-cap-test" }, walletSeedKey);
        await seededWallet.ExpectAsync(HttpStatusCode.OK, "ensure the customer has a wallet");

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
            new { orderId, amount = overCapAmount, destination = "Wallet", reason = "بیش از سقف باقی‌مانده" },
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
            new { orderId, amount = remainingCap, destination = "Wallet", reason = "برابر با سقف باقی‌مانده" },
            acceptedKey);
        await accepted.ExpectAsync(HttpStatusCode.OK, "accept a refund equal to the remaining cap");
        var acceptedId = (await accepted.JsonAsync()).GetProperty("id").GetGuid();
        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[Refunds] WHERE [Id] = @id AND [OrderId] = @order AND [IdempotencyKey] = @key AND [Amount] = @amount AND [Status] = 2",
            ("@id", acceptedId), ("@order", orderId), ("@key", acceptedKey), ("@amount", remainingCap)));
        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Loyalty].[WalletTransactions] wallet INNER JOIN [Orders].[Orders] orders ON orders.[CustomerId] = wallet.[UserId] WHERE orders.[Id] = @order AND wallet.[IdempotencyKey] = @key AND wallet.[Amount] = @amount",
            ("@order", orderId), ("@key", $"refund:{acceptedKey}"), ("@amount", remainingCap)));

        await using var finalScope = _fixture.Factory.Services.CreateAsyncScope();
        var finalDb = finalScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var stillPending = await finalDb.Set<Refund>().AsNoTracking()
            .SingleAsync(item => item.IdempotencyKey == pendingKey);
        Assert.Equal(RefundStatus.Requested, stillPending.Status);
        Assert.Equal(pendingAmount, stillPending.Amount);
    }

    [Fact]
    public async Task Refund_reuses_only_an_exact_matching_wallet_ledger_movement()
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
            new { orderId, amount, destination = "Wallet", reason = "تطبیق گردش قبلی" }, refundKey);
        await response.ExpectAsync(HttpStatusCode.OK, "complete from the exact existing wallet movement");
        Assert.Equal("Succeeded", (await response.JsonAsync()).GetProperty("status").GetString());

        var after = await WalletSnapshotAsync(customerId);
        Assert.Equal(before, after);
        var movement = await WalletMovementAsync(walletKey);
        Assert.Equal(customerId, movement.UserId);
        Assert.Equal(amount, movement.Amount);
        Assert.Equal(WalletTransactionKind.Refund, movement.Kind);
        Assert.Equal(walletKey, movement.Reference);

        await using var verifyScope = _fixture.Factory.Services.CreateAsyncScope();
        var paymentDb = verifyScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var refund = await paymentDb.Set<Refund>().AsNoTracking().SingleAsync(item => item.IdempotencyKey == refundKey);
        Assert.Equal(RefundStatus.Succeeded, refund.Status);
        Assert.NotNull(refund.CompletedAt);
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
            new { orderId, amount, destination = "Wallet", reason = "تست گردش متعارض" }, refundKey);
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
            new { orderId, amount, destination = "Wallet", reason = "تست رزرو سقف" },
            $"wallet-ledger-cap-{Guid.NewGuid():N}");
        await second.ExpectAsync(HttpStatusCode.BadRequest, "keep the pending refund reserved against the paid cap");
        Assert.Equal("payment.already_refunded", await second.ProblemCodeAsync());
    }

    [Fact]
    public async Task Refund_without_a_previous_wallet_movement_creates_one_exact_credit()
    {
        var (_, customer, orderId, _) = await PaidBasketAsync(quantity: 1);
        var customerId = await CustomerIdAsync(customer);
        var amount = await PaidAmountAsync(orderId);
        var refundKey = $"wallet-ledger-fresh-{Guid.NewGuid():N}";
        var walletKey = $"refund:{refundKey}";
        var before = await WalletSnapshotAsync(customerId);
        Assert.Equal(0, before.Count);

        var response = await _fixture.BackOffice.PostJsonAsync("/api/payments/refunds",
            new { orderId, amount, destination = "Wallet", reason = "اعتبار تازه کیف پول" }, refundKey);
        await response.ExpectAsync(HttpStatusCode.OK, "create a new refund wallet credit");
        Assert.Equal("Succeeded", (await response.JsonAsync()).GetProperty("status").GetString());

        var after = await WalletSnapshotAsync(customerId);
        Assert.Equal(1, after.Count);
        Assert.Equal((before.Balance ?? 0m) + amount, after.Balance);
        var movement = await WalletMovementAsync(walletKey);
        Assert.Equal(customerId, movement.UserId);
        Assert.Equal(amount, movement.Amount);
        Assert.Equal(WalletTransactionKind.Refund, movement.Kind);
        Assert.Equal(walletKey, movement.Reference);
    }

    private async Task<Guid> CustomerIdAsync(Session customer)
    {
        var response = await customer.GetAsync("/api/auth/me");
        await response.ExpectAsync(HttpStatusCode.OK, "read the order customer's id");
        return (await response.JsonAsync()).GetProperty("id").GetGuid();
    }

    private static async Task<decimal> PaidAmountAsync(Guid orderId) => await Sql.ScalarAsync(
        "SELECT COALESCE(SUM([Amount]), 0) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order AND [Status] = 2",
        ("@order", orderId));

    private async Task<OnlineShop.Shared.Contracts.WalletMovement> CreditWalletAsync(Guid customerId, decimal amount,
        string reference, string key)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var wallets = scope.ServiceProvider.GetRequiredService<OnlineShop.Shared.Contracts.IWalletService>();
        return await wallets.CreditAsync(customerId, amount, "گردش آماده‌سازی تست بازپرداخت", reference, key);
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

    private async Task<WalletTransaction> WalletMovementAsync(string key)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
        return await db.Set<WalletTransaction>().AsNoTracking().SingleAsync(item => item.IdempotencyKey == key);
    }

    private async Task<long> WalletMovementCountAsync(string key)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LoyaltyDbContext>();
        return await db.Set<WalletTransaction>().AsNoTracking().LongCountAsync(item => item.IdempotencyKey == key);
    }

    private sealed record WalletSnapshot(decimal? Balance, int Count, decimal LedgerTotal, string TransactionIds);

    [Fact]
    public async Task An_unavailable_gateway_keeps_the_order_payable_without_creating_a_transaction()
    {
        var (_, customer, orderId, channel) = await PendingBasketAsync(quantity: 1);
        Assert.Equal(2m, await Sql.ScalarAsync(
            "SELECT [Status] FROM [Orders].[Orders] WHERE [Id] = @order", ("@order", orderId)));
        using var factory = new UnavailablePaymentGatewayFactory();
        using var client = factory.CreateClient();
        var unavailableCustomer = new Session(client, customer.AccessToken);

        var response = await unavailableCustomer.PostJsonAsync("/api/payments/checkout", new { orderId, channelId = channel });

        Assert.True(response.StatusCode == HttpStatusCode.ServiceUnavailable,
            $"Expected 503, got {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        var problem = await response.JsonAsync();
        Assert.Equal("payment.gateway_unavailable", problem.GetProperty("code").GetString());
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Payments].[PaymentTransactions] WHERE [OrderId] = @order", ("@order", orderId)));
        Assert.Equal(2m, await Sql.ScalarAsync(
            "SELECT [Status] FROM [Orders].[Orders] WHERE [Id] = @order", ("@order", orderId)));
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
                new { orderId, amount = paid, destination = "Gateway", reason = "تست هم‌زمانی" },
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

    private async Task<(Guid ProductId, Session Customer, Guid OrderId, Guid Channel)> PaidBasketAsync(decimal quantity)
    {
        var (productId, customer, orderId, channel) = await PendingBasketAsync(quantity);
        var (token, signature) = await TestData.StartPaymentAsync(customer, orderId, channel);
        var confirmed = await TestData.ConfirmPaymentAsync(customer, token, signature);
        await confirmed.ExpectAsync(HttpStatusCode.OK, $"pay order {orderId}");
        return (productId, customer, orderId, channel);
    }
}
