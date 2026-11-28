using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;

namespace OnlineShop.Services.Inventory.Domain.Outbox;

/// <summary>
/// A message written in the same transaction as the stock change it describes. The dispatcher
/// reads it later, so a notification failure can never roll back an inventory movement, and a
/// crash between the two cannot lose the event. Failed messages stay visible with their error.
/// </summary>
internal sealed class OutboxMessage : Entity<OutboxMessageId>
{
    private OutboxMessage(OutboxMessageId id, string type, string payload, DateTimeOffset occurredAt) : base(id)
    {
        if (string.IsNullOrWhiteSpace(type)) throw new ArgumentException("A message type is required.", nameof(type));
        Type = type.Trim();
        Payload = payload ?? string.Empty;
        OccurredAt = occurredAt;
    }

    private OutboxMessage() : base(default) { Type = string.Empty; Payload = string.Empty; }

    public string Type { get; }
    public string Payload { get; }
    public DateTimeOffset OccurredAt { get; }
    public DateTimeOffset? ProcessedAt { get; private set; }
    public int Attempts { get; private set; }
    public string? LastError { get; private set; }

    public bool IsPending => ProcessedAt is null;

    internal static OutboxMessage Create(string type, string payload, DateTimeOffset occurredAt) =>
        new(OutboxMessageId.New(), type, payload, occurredAt);

    internal void MarkProcessed(DateTimeOffset at)
    {
        ProcessedAt = at;
        LastError = null;
    }

    internal void MarkFailed(string error)
    {
        Attempts++;
        LastError = error.Length > 1000 ? error[..1000] : error;
    }
}
