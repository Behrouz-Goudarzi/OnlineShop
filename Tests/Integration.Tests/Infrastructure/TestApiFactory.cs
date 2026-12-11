using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using OnlineShop.Services.Payments.Infrastructure;
using System.Collections.Concurrent;

namespace OnlineShop.Integration.Tests.Infrastructure;

/// <summary>
/// §13: hosts the real API in-process against a real SQL Server database (LocalDB on a developer
/// machine, a SQL Server container in CI), with the same provider, the same migrations and the same
/// seeding path the deployed service uses. Only three
/// things are overridden: the connection strings point at a throw-away database, the editorial
/// storefront seed is off (the tests build the catalogue they need), and the per-IP throttles are
/// lifted because every request comes from one test host address.
/// </summary>
public class TestApiFactory : WebApplicationFactory<Program>
{
    public const string SigningKey = "integration-tests-only-signing-key-0123456789";
    private int _gatewayStartCalls;
    private int _gatewayRefundCalls;
    private int _walletRefundCreditCalls;
    private int _loseNextGatewayStartResponse;
    private int _rejectNextGatewayStart;
    private int _blockNextGatewayStart;
    private TaskCompletionSource? _gatewayStartEntered;
    private TaskCompletionSource? _gatewayStartRelease;
    private PaymentStartCall? _lastGatewayStart;
    private PaymentVerifyCall? _lastGatewayVerify;
    private readonly ConcurrentQueue<PaymentAcceptedStart> _acceptedGatewayStarts = new();
    private readonly string _databaseName;
    private readonly string _connectionString;
    private readonly string _webRoot;
    private readonly IReadOnlyDictionary<string, string> _settings;
    private readonly RecordingNotificationSink _notifications = new();

    public int GatewayStartCalls => Volatile.Read(ref _gatewayStartCalls);
    public int GatewayRefundCalls => Volatile.Read(ref _gatewayRefundCalls);
    public int WalletRefundCreditCalls => Volatile.Read(ref _walletRefundCreditCalls);
    public PaymentStartCall? LastGatewayStart => Volatile.Read(ref _lastGatewayStart);
    public PaymentVerifyCall? LastGatewayVerify => Volatile.Read(ref _lastGatewayVerify);
    public IReadOnlyList<PaymentAcceptedStart> AcceptedGatewayStarts => _acceptedGatewayStarts.ToArray();
    public RecordingNotificationSink Notifications => _notifications;

    internal void LoseNextGatewayStartResponse() => Volatile.Write(ref _loseNextGatewayStartResponse, 1);

    internal void RejectNextGatewayStart() => Volatile.Write(ref _rejectNextGatewayStart, 1);

    internal bool ShouldRejectNextGatewayStart() => Interlocked.Exchange(ref _rejectNextGatewayStart, 0) == 1;

    internal bool ShouldLoseNextGatewayStartResponse() => Interlocked.Exchange(ref _loseNextGatewayStartResponse, 0) == 1;

    internal Task BlockNextGatewayStart()
    {
        _gatewayStartEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _gatewayStartRelease = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Volatile.Write(ref _blockNextGatewayStart, 1);
        return _gatewayStartEntered.Task;
    }

    internal void ReleaseBlockedGatewayStart() => _gatewayStartRelease?.TrySetResult();

    internal void WaitAtGatewayStartBarrier()
    {
        if (Interlocked.Exchange(ref _blockNextGatewayStart, 0) != 1) return;
        _gatewayStartEntered?.TrySetResult();
        if (_gatewayStartRelease?.Task.Wait(TimeSpan.FromSeconds(30)) != true)
            throw new TimeoutException("The test did not release the gateway start barrier.");
    }

    internal void RecordGatewayStart(decimal amount, string currency)
    {
        Volatile.Write(ref _lastGatewayStart, new PaymentStartCall(amount, currency));
        Interlocked.Increment(ref _gatewayStartCalls);
    }

    internal void RecordGatewayRefund() => Interlocked.Increment(ref _gatewayRefundCalls);

    internal void RecordWalletRefundCredit() => Interlocked.Increment(ref _walletRefundCreditCalls);

    internal void RecordGatewayVerify(string token, decimal amount) =>
        Volatile.Write(ref _lastGatewayVerify, new PaymentVerifyCall(token, amount));

    internal void RecordAcceptedGatewayStart(decimal amount, string currency, string token) =>
        _acceptedGatewayStarts.Enqueue(new PaymentAcceptedStart(amount, currency, token));

    private static readonly string DatabaseName =
        Environment.GetEnvironmentVariable("ONLINESHOP_TEST_DB") ?? $"OnlineShopTests_{Guid.NewGuid():N}";

    /// <summary>
    /// LocalDB only exists on Windows, and CI runs on Linux. When <c>ONLINESHOP_TEST_SQL</c> holds a
    /// base connection string (server, credentials, no <c>Database</c>) the suite runs against that
    /// SQL Server instead — the same engine production uses — and each run still creates its own
    /// throw-away database.
    /// </summary>
    private static readonly string? ExternalServer = Environment.GetEnvironmentVariable("ONLINESHOP_TEST_SQL");

    /// <summary>
    /// Uploads land under the web root, so the test host gets a throw-away one. Without this an
    /// accepted image probe would leave a file in the repository's wwwroot on every run.
    /// </summary>
    private static readonly string WebRoot = Path.Combine(Path.GetTempPath(), "onlineshop-tests", DatabaseName);

    static TestApiFactory()
    {
        // The host reads appsettings.Development.json last among the file sources, and its empty
        // "ConnectionStrings:*" values would win over anything added through ConfigureAppConfiguration.
        // Environment variables are loaded after every JSON source, so they are the one place a test
        // can override a value the app itself ships.
        foreach (var (key, value) in Settings)
            Environment.SetEnvironmentVariable(key.Replace(":", "__"), value, EnvironmentVariableTarget.Process);
        Directory.CreateDirectory(WebRoot);
    }

    public TestApiFactory(string? databaseName = null)
    {
        _databaseName = databaseName ?? DatabaseName;
        _connectionString = BuildConnectionString(_databaseName);
        _webRoot = Path.Combine(Path.GetTempPath(), "onlineshop-tests", _databaseName);
        _settings = BuildSettings(_connectionString);
        Directory.CreateDirectory(_webRoot);
    }

    public static string ConnectionString =>
        BuildConnectionString(DatabaseName);

    public string InstanceConnectionString => _connectionString;

    public string InstanceDatabase => _databaseName;

    public static string Database => DatabaseName;

    /// <summary>
    /// The throw-away web root the host serves <c>/Uploads</c> from. Tests that need a real static
    /// file copy it here instead of writing into the repository's wwwroot.
    /// </summary>
    public static string WebRootPath => WebRoot;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        // Keep every uploaded probe image out of the working tree.
        builder.UseWebRoot(_webRoot);
        foreach (var (key, value) in _settings)
            builder.UseSetting(key, value);
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(_settings.ToDictionary(pair => pair.Key, pair => (string?)pair.Value));
        });
        builder.ConfigureTestServices(services =>
        {
            var abandonedCartWorker = services.FirstOrDefault(descriptor =>
                descriptor.ServiceType == typeof(IHostedService)
                && descriptor.ImplementationType == typeof(OnlineShop.Services.Loyalty.Features.AbandonedCarts.AbandonedCartWorker));
            if (abandonedCartWorker is not null) services.Remove(abandonedCartWorker);

            services.RemoveAll<OnlineShop.Shared.Contracts.INotificationSink>();
            services.AddSingleton<OnlineShop.Shared.Contracts.INotificationSink>(_notifications);

            var walletRegistration = services.Last(descriptor =>
                descriptor.ServiceType == typeof(OnlineShop.Shared.Contracts.IPaymentRefundWallet));
            services.RemoveAll<OnlineShop.Shared.Contracts.IPaymentRefundWallet>();
            services.AddScoped<OnlineShop.Shared.Contracts.IPaymentRefundWallet>(provider =>
                new CountingPaymentRefundWallet(
                    (OnlineShop.Shared.Contracts.IPaymentRefundWallet)CreateRegisteredService(walletRegistration, provider),
                    this));

            var gatewayRegistration = services.Last(descriptor => descriptor.ServiceType == typeof(IPaymentGateway));
            services.RemoveAll<IPaymentGateway>();
            services.AddSingleton<IPaymentGateway>(provider => new StartRecordingPaymentGateway(
                (IPaymentGateway)CreateRegisteredService(gatewayRegistration, provider), this));
        });
    }

    private static string BuildConnectionString(string databaseName) =>
        ExternalServer is { Length: > 0 } server
            ? $"{server.TrimEnd(';')};Database={databaseName};" +
              "MultipleActiveResultSets=True;Connect Timeout=60;Max Pool Size=200"
            : $@"Server=(localdb)\MSSQLLocalDB;Database={databaseName};Trusted_Connection=True;" +
              "MultipleActiveResultSets=True;TrustServerCertificate=True;Connect Timeout=60;Max Pool Size=200";

    private static Dictionary<string, string> BuildSettings(string connectionString)
    {
        var settings = new Dictionary<string, string>
        {
                // Every module gets its own key pointing at the same throw-away database, which is
                // exactly how development configures them.
                ["Authentication:SigningKey"] = SigningKey,
                ["Authentication:Issuer"] = "OnlineShop.Api",
                ["Database:MigrateOnStartup"] = "true",
                ["Seed:CreateDemoUsers"] = "true",
                // The storefront seed wipes and replaces the catalogue; the tests own their data.
                ["Seed:StorefrontContent"] = "false",
                ["AllowedHosts"] = "*",
                ["Cors:Origins:0"] = "http://localhost",
                ["Hsts:Preload"] = "false",
                // One test host address sends every request, so a real ceiling would turn the
                // parallel stock and coupon tests into throttle tests. The ceilings themselves are
                // verified by their own probe (WP-security) rather than from here.
                ["RateLimiting:AuthPerMinute"] = "100000",
                ["RateLimiting:OtpRequestPerMinute"] = "100000",
                ["RateLimiting:OtpVerifyPerMinute"] = "100000",
                ["RateLimiting:RefreshPerMinute"] = "100000",
                ["RateLimiting:PublicWritePerMinute"] = "100000",
                ["RateLimiting:UploadsPerMinute"] = "100000",
                ["Inventory:LowStockThreshold"] = "2",
                ["Inventory:BackInStockBatchSize"] = "50",
                ["Inventory:MaxDispatchAttempts"] = "3",
                ["Payments:VerifyAfterMinutes"] = "15",
                ["Payments:CodMaxAmount"] = "500000",
                ["Orders:FulfilmentSlaHours"] = "48"
        };
        foreach (var module in new[]
                 {
                     "Catalog", "Inventory", "Accounting", "Orders", "Payments", "Cart", "Identity",
                     "Engagement", "Content", "Advertising", "Shipping", "SiteSettings", "Audit",
                     "Promotions", "Returns", "Loyalty"
                 })
            settings[$"ConnectionStrings:{module}"] = connectionString;
        return settings;
    }

    private static readonly IReadOnlyDictionary<string, string> Settings = BuildSettings(ConnectionString);

    private static object CreateRegisteredService(ServiceDescriptor descriptor, IServiceProvider provider) =>
        descriptor.ImplementationFactory?.Invoke(provider)
        ?? (descriptor.ImplementationType is { } implementationType
            ? ActivatorUtilities.CreateInstance(provider, implementationType)
            : descriptor.ImplementationInstance
              ?? throw new InvalidOperationException($"No implementation registered for {descriptor.ServiceType}."));
}

public sealed record PaymentStartCall(decimal Amount, string Currency);
public sealed record PaymentAcceptedStart(decimal Amount, string Currency, string Token);
public sealed record PaymentVerifyCall(string Token, decimal Amount);

internal sealed class StartRecordingPaymentGateway(IPaymentGateway inner, TestApiFactory owner) : IPaymentGateway
{
    public string Name => inner.Name;
    public PaymentRedirect Start(decimal amount, string currency)
    {
        owner.RecordGatewayStart(amount, currency);
        owner.WaitAtGatewayStartBarrier();
        if (owner.ShouldRejectNextGatewayStart())
            throw new PaymentGatewayStartRejectedException("Simulated definitive gateway rejection.");
        var accepted = inner.Start(amount, currency);
        owner.RecordAcceptedGatewayStart(amount, currency, accepted.Token);
        if (owner.ShouldLoseNextGatewayStartResponse())
            throw new InvalidOperationException("Simulated response loss after gateway acceptance.");
        return accepted;
    }
    public bool IsSuccessfulCallback(string? status) => inner.IsSuccessfulCallback(status);
    public bool VerifySignature(string token, string? signature) => inner.VerifySignature(token, signature);
    public Task<GatewayVerification> VerifyAsync(string token, decimal amount, CancellationToken cancellationToken = default)
    {
        owner.RecordGatewayVerify(token, amount);
        return inner.VerifyAsync(token, amount, cancellationToken);
    }
    public Task<GatewayRefund> RefundAsync(string token, decimal amount, CancellationToken cancellationToken = default) =>
        RecordAndRefundAsync(token, amount, cancellationToken);

    private async Task<GatewayRefund> RecordAndRefundAsync(string token, decimal amount,
        CancellationToken cancellationToken)
    {
        owner.RecordGatewayRefund();
        return await inner.RefundAsync(token, amount, cancellationToken);
    }
}

internal sealed class CountingPaymentRefundWallet(
    OnlineShop.Shared.Contracts.IPaymentRefundWallet inner, TestApiFactory owner)
    : OnlineShop.Shared.Contracts.IPaymentRefundWallet
{
    public async Task<OnlineShop.Shared.Contracts.WalletMovement> CreditAsync(Guid paymentRefundId, Guid userId,
        decimal refundAmount, string refundCurrency, string reason, string reference, string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        owner.RecordWalletRefundCredit();
        return await inner.CreditAsync(paymentRefundId, userId, refundAmount, refundCurrency, reason, reference,
            idempotencyKey, cancellationToken);
    }

    public Task<OnlineShop.Shared.Contracts.PaymentRefundCreditEvidence?> FindAsync(Guid paymentRefundId,
        CancellationToken cancellationToken = default) => inner.FindAsync(paymentRefundId, cancellationToken);
}
