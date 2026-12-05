using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Payments.Domain.Channels.StronglyTypeds;
using OnlineShop.Services.Payments.Domain.Transactions.Enumerations;
using OnlineShop.Services.Payments.Domain.Transactions.StronglyTypeds;

namespace OnlineShop.Services.Payments.Domain.Transactions;

/// <summary>
/// One attempt to pay one order. The token is what the gateway hands back on return, so a callback
/// is matched to its transaction without trusting anything the browser sends about the amount.
/// </summary>
internal sealed class PaymentTransaction : AggregateRoot<PaymentTransactionId>
{
    private PaymentTransaction(PaymentTransactionId id, Guid orderId, PaymentChannelId channelId, decimal amount,
        string currency, string token, DateTimeOffset createdAt) : base(id)
    {
        if (orderId == Guid.Empty) throw new ArgumentException("A payment needs an order.", nameof(orderId));
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount), "A payment amount must be positive.");
        OrderId = orderId;
        ChannelId = channelId;
        Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        Currency = string.IsNullOrWhiteSpace(currency) ? "IRR" : currency.Trim();
        Token = string.IsNullOrWhiteSpace(token) ? throw new ArgumentException("A gateway token is required.", nameof(token)) : token;
        CreatedAt = createdAt;
        Status = PaymentTransactionStatus.Pending;
    }

    private PaymentTransaction() : base(default) { Currency = "IRR"; Token = string.Empty; }

    public Guid OrderId { get; }
    public PaymentChannelId ChannelId { get; }
    public decimal Amount { get; }
    public string Currency { get; }
    public string Token { get; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset? SettledAt { get; private set; }
    public string? Reference { get; private set; }
    public PaymentTransactionStatus Status { get; private set; }
    public int CompletedVerificationRetries { get; private set; } = 0;
    public DateTimeOffset? NextVerificationAtUtc { get; private set; } = null;
    public bool RequiresManualVerification { get; private set; } = false;

    public bool IsSettled => Status == PaymentTransactionStatus.Succeeded;

    public static PaymentTransaction Create(Guid orderId, PaymentChannelId channelId, decimal amount, string currency,
        string token, DateTimeOffset createdAt) =>
        new(PaymentTransactionId.New(), orderId, channelId, amount, currency, token, createdAt);

    public static PaymentTransaction Create(Guid id, Guid orderId, PaymentChannelId channelId, decimal amount,
        string currency, string token, DateTimeOffset createdAt) =>
        new(PaymentTransactionId.From(id), orderId, channelId, amount, currency, token, createdAt);

    public void Succeed(string? reference, DateTimeOffset at)
    {
        if (Status == PaymentTransactionStatus.Succeeded) return;
        if (Status != PaymentTransactionStatus.Pending)
            throw new InvalidOperationException("Only a pending payment can succeed.");
        Status = PaymentTransactionStatus.Succeeded;
        Reference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();
        SettledAt = at;
    }

    public void Fail(string? reference, DateTimeOffset at)
    {
        if (Status != PaymentTransactionStatus.Pending) return;
        Status = PaymentTransactionStatus.Failed;
        Reference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();
        SettledAt = at;
    }
}
