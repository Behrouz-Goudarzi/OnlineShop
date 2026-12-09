using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OnlineShop.Integration.Tests.Infrastructure;
using OnlineShop.Services.Inventory;
using OnlineShop.Services.Inventory.Persistence;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Database;
using OnlineShop.Shared.Seedwork;
using Xunit;

namespace OnlineShop.Integration.Tests;

[Collection(IntegrationCollection.Name)]
public sealed class InventoryOutboxConcurrencyTests(ApiFixture fixture)
{
    [Fact]
    public async Task Two_dispatchers_send_a_pending_back_in_stock_message_only_once_concurrently()
    {
        var productId = Guid.NewGuid();
        var outboxId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var occurredAt = new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var email = $"{Guid.NewGuid():N}@example.test";
        await Sql.StatementAsync(
            "INSERT INTO [Inventory].[BackInStockSubscriptions] ([Id], [ProductId], [Email], [CreatedAt], [NotifiedAt]) " +
            "VALUES (@id, @product, @email, @created, NULL)",
            ("@id", Guid.NewGuid()), ("@product", productId), ("@email", email), ("@created", now));
        await Sql.StatementAsync(
            "INSERT INTO [Inventory].[OutboxMessages] ([Id], [Type], [Payload], [OccurredAt], [ProcessedAt], [Attempts], [LastError]) " +
            "VALUES (@id, N'BackInStock', @payload, @occurred, NULL, 0, NULL)",
            ("@id", outboxId), ("@payload", productId.ToString("N")), ("@occurred", occurredAt));

        var sink = new BlockingNotificationSink(email);
        var scopes = new DispatcherScopeFactory(sink);
        var dispatcherType = typeof(InventoryDbContext).Assembly.GetType(
            "OnlineShop.Services.Inventory.Features.Outbox.InventoryOutboxDispatcher", throwOnError: true)!;
        var loggerType = typeof(ILogger<>).MakeGenericType(dispatcherType);
        var logger = fixture.Factory.Services.GetRequiredService(loggerType);
        var options = Options.Create(new InventoryOptions { BackInStockBatchSize = 50, MaxDispatchAttempts = 3 });
        var first = CreateDispatcher(dispatcherType, scopes, options, logger);
        var second = CreateDispatcher(dispatcherType, scopes, options, logger);

        var firstDispatch = DispatchAsync(dispatcherType, first);
        await sink.FirstSendEntered.Task.WaitAsync(TimeSpan.FromSeconds(10));

        // A remains inside the external send with the batch lock held. B must skip this tick
        // rather than send the same notification.
        var secondDispatch = DispatchAsync(dispatcherType, second);
        await secondDispatch.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(1, sink.SentCount);

        sink.ReleaseFirstSend.TrySetResult();
        await firstDispatch.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Inventory].[BackInStockSubscriptions] WHERE [ProductId] = @product AND [NotifiedAt] IS NOT NULL",
            ("@product", productId)));

        // The dispatcher checks for remaining subscriptions before saving the tracked notification,
        // so the following tick retires this already-delivered outbox row without sending again.
        var finalDispatch = CreateDispatcher(dispatcherType, scopes, options, logger);
        await DispatchAsync(dispatcherType, finalDispatch).WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(1, sink.SentCount);
        Assert.Equal(1L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Inventory].[OutboxMessages] WHERE [Id] = @id AND [ProcessedAt] IS NOT NULL",
            ("@id", outboxId)));
    }

    [Fact]
    public async Task One_dispatcher_delivers_pending_messages_in_occurred_order_without_dropping_them()
    {
        var firstProductId = Guid.NewGuid();
        var secondProductId = Guid.NewGuid();
        var firstOutboxId = Guid.NewGuid();
        var secondOutboxId = Guid.NewGuid();
        var firstEmail = $"{Guid.NewGuid():N}@example.test";
        var secondEmail = $"{Guid.NewGuid():N}@example.test";
        var firstOccurredAt = new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var secondOccurredAt = firstOccurredAt.AddDays(1);

        await Sql.StatementAsync(
            "INSERT INTO [Inventory].[BackInStockSubscriptions] ([Id], [ProductId], [Email], [CreatedAt], [NotifiedAt]) " +
            "VALUES (@id, @product, @email, @created, NULL)",
            ("@id", Guid.NewGuid()), ("@product", firstProductId), ("@email", firstEmail), ("@created", firstOccurredAt));
        await Sql.StatementAsync(
            "INSERT INTO [Inventory].[BackInStockSubscriptions] ([Id], [ProductId], [Email], [CreatedAt], [NotifiedAt]) " +
            "VALUES (@id, @product, @email, @created, NULL)",
            ("@id", Guid.NewGuid()), ("@product", secondProductId), ("@email", secondEmail), ("@created", secondOccurredAt));
        await Sql.StatementAsync(
            "INSERT INTO [Inventory].[OutboxMessages] ([Id], [Type], [Payload], [OccurredAt], [ProcessedAt], [Attempts], [LastError]) " +
            "VALUES (@id, N'BackInStock', @payload, @occurred, NULL, 0, NULL)",
            ("@id", firstOutboxId), ("@payload", firstProductId.ToString("N")), ("@occurred", firstOccurredAt));
        await Sql.StatementAsync(
            "INSERT INTO [Inventory].[OutboxMessages] ([Id], [Type], [Payload], [OccurredAt], [ProcessedAt], [Attempts], [LastError]) " +
            "VALUES (@id, N'BackInStock', @payload, @occurred, NULL, 0, NULL)",
            ("@id", secondOutboxId), ("@payload", secondProductId.ToString("N")), ("@occurred", secondOccurredAt));

        var sink = new RecordingNotificationSink(firstEmail, secondEmail);
        var scopes = new DispatcherScopeFactory(sink);
        var dispatcherType = typeof(InventoryDbContext).Assembly.GetType(
            "OnlineShop.Services.Inventory.Features.Outbox.InventoryOutboxDispatcher", throwOnError: true)!;
        var loggerType = typeof(ILogger<>).MakeGenericType(dispatcherType);
        var logger = fixture.Factory.Services.GetRequiredService(loggerType);
        var options = Options.Create(new InventoryOptions { BackInStockBatchSize = 50, MaxDispatchAttempts = 3 });
        var dispatcher = CreateDispatcher(dispatcherType, scopes, options, logger);

        await DispatchAsync(dispatcherType, dispatcher).WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(new[] { firstEmail, secondEmail }, sink.Recipients);
        var finalDispatcher = CreateDispatcher(dispatcherType, scopes, options, logger);
        await DispatchAsync(dispatcherType, finalDispatcher).WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(new[] { firstEmail, secondEmail }, sink.Recipients);
        Assert.Equal(2L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Inventory].[OutboxMessages] " +
            "WHERE [Id] IN (@first, @second) AND [ProcessedAt] IS NOT NULL",
            ("@first", firstOutboxId), ("@second", secondOutboxId)));
        Assert.Equal(2L, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Inventory].[BackInStockSubscriptions] " +
            "WHERE [ProductId] IN (@first, @second) AND [NotifiedAt] IS NOT NULL",
            ("@first", firstProductId), ("@second", secondProductId)));
    }

    private static object CreateDispatcher(Type dispatcherType, IServiceScopeFactory scopes,
        IOptions<InventoryOptions> options, object logger)
    {
        var constructor = dispatcherType.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Single();
        return constructor.Invoke([scopes, options, logger]);
    }

    private static Task DispatchAsync(Type dispatcherType, object dispatcher)
    {
        var method = dispatcherType.GetMethod("DispatchAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        return (Task)method.Invoke(dispatcher, [CancellationToken.None])!;
    }

    private sealed class DispatcherScopeFactory(INotificationSink sink) : IServiceScopeFactory
    {
        public IServiceScope CreateScope()
        {
            var efServices = new ServiceCollection()
                .AddEntityFrameworkSqlServer()
                .AddSingleton<IDomainEventDispatcher, NoOpDomainEventDispatcher>()
                .BuildServiceProvider();
            var db = new InventoryDbContext(new DbContextOptionsBuilder<InventoryDbContext>()
                .UseSqlServer(TestApiFactory.ConnectionString)
                .UseInternalServiceProvider(efServices)
                .Options);
            var dbContextInterface = typeof(InventoryDbContext).Assembly.GetType(
                "OnlineShop.Services.Inventory.Persistence.IInventoryDbContext", throwOnError: true)!;
            var services = new ServiceCollection();
            services.AddSingleton(db);
            services.AddSingleton(dbContextInterface, db);
            services.AddSingleton(sink);
            return new DispatcherScope(services.BuildServiceProvider(), db, efServices);
        }
    }

    private sealed class DispatcherScope(ServiceProvider serviceProvider, InventoryDbContext db,
        ServiceProvider efServices) : IServiceScope
    {
        private readonly ServiceProvider _serviceProvider = serviceProvider;
        public IServiceProvider ServiceProvider => _serviceProvider;

        public void Dispose()
        {
            _serviceProvider.Dispose();
            db.Dispose();
            efServices.Dispose();
        }
    }

    private sealed class NoOpDomainEventDispatcher : IDomainEventDispatcher
    {
        public Task DispatchAsync(IReadOnlyCollection<IDomainEvent> events,
            CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class BlockingNotificationSink(string targetEmail) : INotificationSink
    {
        private int _sentCount;
        public int SentCount => Volatile.Read(ref _sentCount);
        public TaskCompletionSource FirstSendEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource ReleaseFirstSend { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task SendAsync(NotificationMessage message, CancellationToken cancellationToken = default)
        {
            if (!string.Equals(message.Recipient, targetEmail, StringComparison.Ordinal)) return;
            var count = Interlocked.Increment(ref _sentCount);
            if (count == 1)
            {
                FirstSendEntered.TrySetResult();
                await ReleaseFirstSend.Task.WaitAsync(cancellationToken);
            }
        }
    }

    private sealed class RecordingNotificationSink(string firstEmail, string secondEmail) : INotificationSink
    {
        private readonly List<string> _recipients = [];
        public IReadOnlyList<string> Recipients => _recipients;

        public Task SendAsync(NotificationMessage message, CancellationToken cancellationToken = default)
        {
            if (message.Recipient == firstEmail || message.Recipient == secondEmail)
                _recipients.Add(message.Recipient);
            return Task.CompletedTask;
        }
    }
}
