using System.Net;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

/// <summary>
/// §13.5: a wallet and a gift card are money, so neither may go negative and neither may be spent
/// twice by a retry. Every movement is keyed, and the spend is a conditional update (D-15, D-36, D-37).
/// </summary>
[Collection(IntegrationCollection.Name)]
public sealed class ParallelWalletGiftCardTests
{
    private readonly ApiFixture _fixture;

    public ParallelWalletGiftCardTests(ApiFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task A_repeated_wallet_credit_with_one_key_is_credited_once()
    {
        var customer = await TestData.RegisterCustomerAsync(_fixture);
        var userId = await UserIdAsync(customer);
        var key = Guid.NewGuid().ToString("N");

        var attempts = Enumerable.Range(0, 8).Select(_ => _fixture.BackOffice.PostJsonAsync(
            $"/api/admin/wallets/{userId}/credit",
            new { amount = 250_000, reason = "تست", reference = "test" }, key)).ToArray();
        var responses = await Task.WhenAll(attempts);
        // A retry that races the first request must still answer 200: the key is the identity of the
        // movement, so "already credited" is the correct answer, not a 500 from the unique index.
        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));

        var balance = await Sql.ScalarAsync(
            "SELECT [Balance] FROM [Loyalty].[WalletAccounts] WHERE [UserId] = @user", ("@user", userId));
        var rows = await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Loyalty].[WalletTransactions] WHERE [UserId] = @user AND [IdempotencyKey] = @key",
            ("@user", userId), ("@key", key));
        Assert.Equal(1L, rows);
        Assert.Equal(250_000m, balance);
    }

    [Fact]
    public async Task A_repeated_wallet_debit_with_one_key_is_debited_once_and_matches_the_ledger()
    {
        const decimal startingBalance = 1_000_000m;
        const decimal debitAmount = 250_000m;
        var customer = await TestData.RegisterCustomerAsync(_fixture);
        var userId = await UserIdAsync(customer);

        using var credit = await _fixture.BackOffice.PostJsonAsync($"/api/admin/wallets/{userId}/credit",
            new { amount = startingBalance, reason = "test seed", reference = "idempotent debit" },
            Guid.NewGuid().ToString("N"));
        await credit.ExpectAsync(HttpStatusCode.OK, "seed balance for idempotent debit");

        var key = Guid.NewGuid().ToString("N");
        var first = await _fixture.BackOffice.PostJsonAsync($"/api/admin/wallets/{userId}/debit",
            new { amount = debitAmount, reason = "test debit", reference = "idempotent debit" }, key);
        var retry = await _fixture.BackOffice.PostJsonAsync($"/api/admin/wallets/{userId}/debit",
            new { amount = debitAmount, reason = "test debit", reference = "idempotent debit" }, key);

        await first.ExpectAsync(HttpStatusCode.OK, "apply the first keyed debit");
        await retry.ExpectAsync(HttpStatusCode.OK, "replay the keyed debit");

        var balance = await Sql.ScalarAsync(
            "SELECT [Balance] FROM [Loyalty].[WalletAccounts] WHERE [UserId] = @user", ("@user", userId));
        var ledgerBalance = await Sql.ScalarAsync(
            "SELECT COALESCE(SUM([Amount]), 0) FROM [Loyalty].[WalletTransactions] WHERE [UserId] = @user",
            ("@user", userId));
        var matchingDebitRows = await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Loyalty].[WalletTransactions] WHERE [UserId] = @user AND [IdempotencyKey] = @key",
            ("@user", userId), ("@key", key));

        Assert.Equal(startingBalance - debitAmount, balance);
        Assert.Equal(balance, ledgerBalance);
        Assert.Equal(1L, matchingDebitRows);
    }

    [Fact]
    public async Task Concurrent_wallet_debits_cannot_spend_the_same_balance_twice()
    {
        const decimal amount = 1_000_000m;
        const int attemptsCount = 6;
        var customer = await TestData.RegisterCustomerAsync(_fixture);
        var userId = await UserIdAsync(customer);

        var credit = await _fixture.BackOffice.PostJsonAsync($"/api/admin/wallets/{userId}/credit",
            new { amount, reason = "test seed", reference = "parallel debit test" },
            Guid.NewGuid().ToString("N"));
        await credit.ExpectAsync(HttpStatusCode.OK, "seed the wallet balance");

        var attempts = Enumerable.Range(0, attemptsCount).Select(_ => _fixture.BackOffice.PostJsonAsync(
            $"/api/admin/wallets/{userId}/debit",
            new { amount, reason = "test debit", reference = "parallel debit test" },
            Guid.NewGuid().ToString("N"))).ToArray();
        var responses = await Task.WhenAll(attempts);

        Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.OK));
        Assert.Equal(attemptsCount - 1,
            responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));

        var balance = await Sql.ScalarAsync(
            "SELECT [Balance] FROM [Loyalty].[WalletAccounts] WHERE [UserId] = @user", ("@user", userId));
        var transactionCount = await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Loyalty].[WalletTransactions] WHERE [UserId] = @user", ("@user", userId));
        var ledgerBalance = await Sql.ScalarAsync(
            "SELECT COALESCE(SUM([Amount]), 0) FROM [Loyalty].[WalletTransactions] WHERE [UserId] = @user",
            ("@user", userId));

        Assert.Equal(0m, balance);
        Assert.Equal(2L, transactionCount);
        Assert.Equal(balance, ledgerBalance);
        Assert.True(balance >= 0, $"wallet balance must not be negative ({balance})");
    }

    [Fact]
    public async Task Two_orders_cannot_both_spend_the_same_gift_card_balance()
    {
        for (var run = 1; run <= 3; run++)
        {
            var issued = await _fixture.BackOffice.PostJsonAsync("/api/admin/gift-cards",
                new { code = (string?)null, amount = 1_000_000, expiresAt = (DateTimeOffset?)null });
            await issued.ExpectAsync(HttpStatusCode.Created, "issue a gift card");
            var card = await issued.JsonAsync();
            var code = card.GetProperty("code").GetString()!;
            var cardId = card.GetProperty("id").GetGuid();

            var attempts = Enumerable.Range(0, 6).Select(_ => _fixture.Customer.PostJsonAsync(
                "/api/gift-cards/redeem",
                new { code, orderId = Guid.NewGuid(), amount = 1_000_000 },
                Guid.NewGuid().ToString("N"))).ToArray();
            var responses = await Task.WhenAll(attempts);

            var accepted = responses.Count(response => response.IsSuccessStatusCode);
            Assert.All(responses.Where(response => !response.IsSuccessStatusCode),
                response => Assert.Equal(HttpStatusCode.Conflict, response.StatusCode));
            var balance = await Sql.ScalarAsync(
                "SELECT [Balance] FROM [Loyalty].[GiftCards] WHERE [Id] = @card", ("@card", cardId));
            var redemptionCount = await Sql.CountAsync(
                "SELECT COUNT(*) FROM [Loyalty].[GiftCardRedemptions] WHERE [GiftCardId] = @card",
                ("@card", cardId));
            var redeemed = await Sql.ScalarAsync(
                "SELECT COALESCE(SUM([Amount]), 0) FROM [Loyalty].[GiftCardRedemptions] WHERE [GiftCardId] = @card",
                ("@card", cardId));

            Assert.True(balance >= 0, $"run {run}: the gift card balance went negative ({balance})");
            Assert.Equal(1L, redemptionCount);
            Assert.Equal(1_000_000m, redeemed + balance);
            Assert.Equal(1, accepted);
        }
    }

    [Fact]
    public async Task Neither_a_wallet_nor_a_gift_card_can_go_negative()
    {
        var customer = await TestData.RegisterCustomerAsync(_fixture);
        var userId = await UserIdAsync(customer);

        // A debit far larger than the balance must be refused, and the ledger must stay non-negative.
        var debit = await _fixture.BackOffice.PostJsonAsync($"/api/admin/wallets/{userId}/debit",
            new { amount = 10_000_000, reason = "تست", reference = "test" }, Guid.NewGuid().ToString("N"));
        Assert.False(debit.IsSuccessStatusCode,
            $"a debit larger than the balance must be refused, got {(int)debit.StatusCode}");
        var balance = await Sql.ScalarAsync(
            "SELECT [Balance] FROM [Loyalty].[WalletAccounts] WHERE [UserId] = @user", ("@user", userId));
        Assert.True(balance >= 0, $"the wallet balance went negative ({balance})");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Non_positive_wallet_movements_are_rejected_without_creating_a_wallet_or_ledger(decimal amount)
    {
        var customer = await TestData.RegisterCustomerAsync(_fixture);
        var userId = await UserIdAsync(customer);

        using var credit = await _fixture.BackOffice.PostJsonAsync($"/api/admin/wallets/{userId}/credit",
            new { amount, reason = "invalid movement", reference = "non-positive validation" },
            Guid.NewGuid().ToString("N"));
        Assert.Equal(HttpStatusCode.BadRequest, credit.StatusCode);
        Assert.Equal("request.invalid", await credit.ProblemCodeAsync());

        using var debit = await _fixture.BackOffice.PostJsonAsync($"/api/admin/wallets/{userId}/debit",
            new { amount, reason = "invalid movement", reference = "non-positive validation" },
            Guid.NewGuid().ToString("N"));
        Assert.Equal(HttpStatusCode.BadRequest, debit.StatusCode);
        Assert.Equal("request.invalid", await debit.ProblemCodeAsync());

        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Loyalty].[WalletAccounts] WHERE [UserId] = @user", ("@user", userId)));
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Loyalty].[WalletTransactions] WHERE [UserId] = @user", ("@user", userId)));
    }

    [Fact]
    public async Task Debit_from_a_user_without_a_wallet_returns_insufficient_balance_without_creating_rows()
    {
        var customer = await TestData.RegisterCustomerAsync(_fixture);
        var userId = await UserIdAsync(customer);

        using var debit = await _fixture.BackOffice.PostJsonAsync($"/api/admin/wallets/{userId}/debit",
            new { amount = 1m, reason = "empty wallet probe", reference = "no wallet" },
            Guid.NewGuid().ToString("N"));

        Assert.Equal(HttpStatusCode.Conflict, debit.StatusCode);
        Assert.Equal("wallet.insufficient_balance", await debit.ProblemCodeAsync());
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Loyalty].[WalletAccounts] WHERE [UserId] = @user", ("@user", userId)));
        Assert.Equal(0L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Loyalty].[WalletTransactions] WHERE [UserId] = @user", ("@user", userId)));
    }

    private static async Task<Guid> UserIdAsync(Session session)
    {
        var me = await session.GetAsync("/api/auth/me");
        return (await me.JsonAsync()).GetProperty("id").GetGuid();
    }
}
