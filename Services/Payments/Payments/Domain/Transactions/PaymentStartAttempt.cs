using OnlineShop.Services.Payments.Domain.Transactions.Enumerations;

namespace OnlineShop.Services.Payments.Domain.Transactions;

/// <summary>
/// Durable server-side claim for starting one payment. The ID is internal and is not a PSP
/// idempotency key. In-progress, unknown, and started attempts remain exclusive for their order.
/// </summary>
internal sealed class PaymentStartAttempt
{
    private PaymentStartAttempt(Guid id, Guid orderId, Guid channelId, decimal amount, string currency,
        DateTimeOffset createdAt, string? idempotencyKey)
    {
        if (id == Guid.Empty) throw new ArgumentException("An attempt ID is required.", nameof(id));
        if (orderId == Guid.Empty) throw new ArgumentException("An order ID is required.", nameof(orderId));
        if (channelId == Guid.Empty) throw new ArgumentException("A channel ID is required.", nameof(channelId));
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        Id = id;
        OrderId = orderId;
        ChannelId = channelId;
        Amount = amount;
        Currency = string.IsNullOrWhiteSpace(currency)
            ? throw new ArgumentException("A currency is required.", nameof(currency))
            : currency.Trim();
        IdempotencyKey = string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey.Trim();
        if (IdempotencyKey is { Length: > 128 })
            throw new ArgumentOutOfRangeException(nameof(idempotencyKey), "An idempotency key cannot exceed 128 characters.");
        CreatedAt = createdAt;
        // Until this request receives and persists a definitive gateway result, the claim's
        // outcome is unknown. Persist that conservative state before the network call begins.
        Status = PaymentStartAttemptStatus.OutcomeUnknown;
    }

    private PaymentStartAttempt() { Currency = string.Empty; }

    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid ChannelId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; }
    public PaymentStartAttemptStatus Status { get; private set; }
    public string? GatewayToken { get; private set; }
    public string? RedirectUrl { get; private set; }
    public string? IdempotencyKey { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public bool IsActive => Status is PaymentStartAttemptStatus.InProgress
        or PaymentStartAttemptStatus.OutcomeUnknown
        or PaymentStartAttemptStatus.Started;

    public static PaymentStartAttempt Create(Guid id, Guid orderId, Guid channelId, decimal amount,
        string currency, DateTimeOffset createdAt, string? idempotencyKey = null) =>
        new(id, orderId, channelId, amount, currency, createdAt, idempotencyKey);

    public bool Matches(Guid channelId, decimal amount, string currency) =>
        ChannelId == channelId && Amount == amount
        && string.Equals(Currency, currency, StringComparison.OrdinalIgnoreCase);

    public void MarkStarted(string token, string redirectUrl)
    {
        if (Status != PaymentStartAttemptStatus.OutcomeUnknown)
            throw new InvalidOperationException("Only an unresolved start attempt can receive a gateway result.");
        if (string.IsNullOrWhiteSpace(token)) throw new ArgumentException("A gateway token is required.", nameof(token));
        if (string.IsNullOrWhiteSpace(redirectUrl)) throw new ArgumentException("A redirect URL is required.", nameof(redirectUrl));
        GatewayToken = token;
        RedirectUrl = redirectUrl;
        Status = PaymentStartAttemptStatus.Started;
    }

    public void MarkOutcomeUnknown()
    {
        if (Status == PaymentStartAttemptStatus.InProgress)
            Status = PaymentStartAttemptStatus.OutcomeUnknown;
    }

    public void MarkRejected()
    {
        if (Status == PaymentStartAttemptStatus.OutcomeUnknown)
            Status = PaymentStartAttemptStatus.Rejected;
    }

    public void MarkCompleted()
    {
        if (Status == PaymentStartAttemptStatus.Started)
            Status = PaymentStartAttemptStatus.Completed;
    }
}
