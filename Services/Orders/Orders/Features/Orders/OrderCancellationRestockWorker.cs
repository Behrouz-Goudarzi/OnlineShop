using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OnlineShop.Services.Orders.Features.Orders.Commands.CancelOrderLines;
using OnlineShop.Services.Orders.Persistence;
using OnlineShop.Shared;

namespace OnlineShop.Services.Orders.Features.Orders;

internal sealed class OrderCancellationRestockWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly CancellationRestockWorkerSettings _settings;
    private readonly ILogger<OrderCancellationRestockWorker> _logger;
    private readonly IClock _clock;

    public OrderCancellationRestockWorker(IServiceScopeFactory scopes, IOptions<OrdersOptions> options,
        ILogger<OrderCancellationRestockWorker> logger, IClock clock)
    {
        _scopes = scopes;
        _settings = options.Value.CancellationRestockWorker;
        _logger = logger;
        _clock = clock;

        if (!_settings.Enabled)
            _logger.LogWarning("Cancellation restock worker is disabled; pending restock deliveries will not be retried autonomously.");
        else
        {
            ValidateSettings(_settings);
            if (_settings.MinAge > _settings.Interval)
                _logger.LogWarning("Cancellation restock worker MinAge {MinAge} exceeds Interval {Interval}; pending deliveries may wait an extra interval.",
                    _settings.MinAge, _settings.Interval);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_settings.Enabled) return;

        using var timer = new PeriodicTimer(_settings.Interval);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DispatchPendingOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "Cancellation restock worker sweep failed; it will retry on the next tick.");
            }

            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken)) return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
        }
    }

    internal async Task DispatchPendingOnceAsync(CancellationToken cancellationToken)
    {
        if (!_settings.Enabled) return;

        ValidateSettings(_settings);
        var now = _clock.UtcNow;
        var eligibleBefore = now - _settings.MinAge;
        var leaseUntil = now + Max(_settings.Interval, _settings.MaxBackoff);

        await using var scope = _scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IOrdersDbContext>();
        var candidateIds = await GetPendingOperationIdsAsync(db, _clock, _settings.MinAge, _settings.BatchSize,
            cancellationToken);
        var candidates = await db.Set<OrderCancellationOperation>().AsNoTracking()
            .Where(operation => candidateIds.Contains(operation.OperationId))
            .OrderBy(operation => operation.CreatedAt)
            .ThenBy(operation => operation.OperationId)
            .Select(operation => new PendingOperation(operation.OperationId, operation.AttemptCount))
            .ToListAsync(cancellationToken);

        var handler = scope.ServiceProvider.GetRequiredService<DeliverOrderCancellationRestockHandler>();
        foreach (var candidate in candidates)
        {
            var claimed = await db.Set<OrderCancellationOperation>()
                .Where(operation => operation.OperationId == candidate.OperationId
                    && operation.InventoryRestockConfirmedAt == null
                    && operation.BlockedAt == null
                    && operation.CreatedAt <= eligibleBefore
                    && (operation.NextAttemptAt == null || operation.NextAttemptAt <= now))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(operation => operation.NextAttemptAt, leaseUntil)
                    .SetProperty(operation => operation.AttemptCount, operation => operation.AttemptCount + 1),
                    cancellationToken);
            if (claimed != 1) continue;

            var attempt = candidate.AttemptCount + 1;
            try
            {
                var result = await handler.HandleAsync(candidate.OperationId, cancellationToken);
                switch (result.Status)
                {
                    case OrderCancellationRestockDeliveryStatus.Confirmed:
                    case OrderCancellationRestockDeliveryStatus.AlreadyConfirmed:
                        await ClearClaimAsync(db, candidate.OperationId, attempt, leaseUntil, cancellationToken);
                        break;
                    case OrderCancellationRestockDeliveryStatus.Blocked:
                        await db.Set<OrderCancellationOperation>()
                            .Where(operation => operation.OperationId == candidate.OperationId
                                && operation.AttemptCount == attempt && operation.NextAttemptAt == leaseUntil
                                && operation.InventoryRestockConfirmedAt == null)
                            .ExecuteUpdateAsync(setters => setters
                                .SetProperty(operation => operation.BlockedAt, now)
                                .SetProperty(operation => operation.NextAttemptAt, (DateTimeOffset?)null),
                                cancellationToken);
                        _logger.LogWarning("Cancellation restock operation {OperationId} is blocked and will not be retried.",
                            candidate.OperationId);
                        break;
                    case OrderCancellationRestockDeliveryStatus.Retryable:
                        await ScheduleRetryAsync(db, candidate.OperationId, attempt, leaseUntil, now, cancellationToken);
                        break;
                    case OrderCancellationRestockDeliveryStatus.OperationNotFound:
                        await ClearClaimAsync(db, candidate.OperationId, attempt, leaseUntil, cancellationToken);
                        break;
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                await ScheduleRetryAsync(db, candidate.OperationId, attempt, leaseUntil, now, cancellationToken);
                _logger.LogWarning(exception, "Cancellation restock operation {OperationId} failed on attempt {AttemptCount}; it will retry after backoff.",
                    candidate.OperationId, attempt);
            }
        }
    }

    internal static Task<List<Guid>> GetPendingOperationIdsAsync(IOrdersDbContext db, IClock clock,
        TimeSpan minimumAge, int batchSize, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        return db.Set<OrderCancellationOperation>().AsNoTracking()
            .Where(operation => operation.InventoryRestockConfirmedAt == null
                && operation.BlockedAt == null
                && operation.CreatedAt <= now - minimumAge
                && (operation.NextAttemptAt == null || operation.NextAttemptAt <= now))
            .OrderBy(operation => operation.CreatedAt)
            .ThenBy(operation => operation.OperationId)
            .Take(batchSize)
            .Select(operation => operation.OperationId)
            .ToListAsync(cancellationToken);
    }

    private async Task ScheduleRetryAsync(IOrdersDbContext db, Guid operationId, int attempt,
        DateTimeOffset leaseUntil, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var nextAttempt = now + GetBackoff(_settings, attempt);
        await db.Set<OrderCancellationOperation>()
            .Where(operation => operation.OperationId == operationId
                && operation.AttemptCount == attempt && operation.NextAttemptAt == leaseUntil
                && operation.InventoryRestockConfirmedAt == null && operation.BlockedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(operation => operation.NextAttemptAt, nextAttempt), cancellationToken);
    }

    private static Task<int> ClearClaimAsync(IOrdersDbContext db, Guid operationId, int attempt,
        DateTimeOffset leaseUntil, CancellationToken cancellationToken) =>
        db.Set<OrderCancellationOperation>()
            .Where(operation => operation.OperationId == operationId
                && operation.AttemptCount == attempt && operation.NextAttemptAt == leaseUntil)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(operation => operation.NextAttemptAt, (DateTimeOffset?)null), cancellationToken);

    private static TimeSpan GetBackoff(CancellationRestockWorkerSettings settings, int attempt)
    {
        var ticks = settings.BaseBackoff.Ticks;
        for (var index = 0; index < attempt && ticks < settings.MaxBackoff.Ticks; index++)
            ticks = ticks > settings.MaxBackoff.Ticks / 2 ? settings.MaxBackoff.Ticks : ticks * 2;
        return TimeSpan.FromTicks(Math.Min(ticks, settings.MaxBackoff.Ticks));
    }

    private static void ValidateSettings(CancellationRestockWorkerSettings settings)
    {
        if (settings.Interval <= TimeSpan.Zero || settings.MinAge < TimeSpan.Zero || settings.BatchSize <= 0
            || settings.BaseBackoff <= TimeSpan.Zero || settings.MaxBackoff < settings.BaseBackoff)
            throw new InvalidOperationException("Cancellation restock worker settings are invalid.");
    }

    private static TimeSpan Max(TimeSpan left, TimeSpan right) => left >= right ? left : right;

    private sealed record PendingOperation(Guid OperationId, int AttemptCount);
}
