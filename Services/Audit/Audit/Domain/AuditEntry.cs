namespace OnlineShop.Services.Audit.Domain;

/// <summary>
/// One recorded administrative action. Append-only: there is no update or delete path.
/// Field-level before/after values are optional; the request shape is always recorded so an
/// action can be traced even when the payload is not captured.
/// </summary>
public sealed class AuditEntry
{
    private AuditEntry() { }

    private AuditEntry(
        Guid id,
        DateTimeOffset occurredAt,
        string? actorId,
        string? actorName,
        string action,
        string entityType,
        string? entityId,
        string? before,
        string? after,
        string? ipAddress,
        int statusCode)
    {
        Id = id;
        OccurredAt = occurredAt;
        ActorId = actorId;
        ActorName = actorName;
        Action = action;
        EntityType = entityType;
        EntityId = entityId;
        Before = before;
        After = after;
        IpAddress = ipAddress;
        StatusCode = statusCode;
    }

    public Guid Id { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
    public string? ActorId { get; private set; }
    public string? ActorName { get; private set; }
    /// <summary>HTTP method plus route, for example <c>PUT /api/catalog/products/{id}/price</c>.</summary>
    public string Action { get; private set; } = string.Empty;
    public string EntityType { get; private set; } = string.Empty;
    public string? EntityId { get; private set; }
    public string? Before { get; private set; }
    public string? After { get; private set; }
    public string? IpAddress { get; private set; }
    public int StatusCode { get; private set; }

    public static AuditEntry Create(
        string action,
        string entityType,
        string? entityId = null,
        string? actorId = null,
        string? actorName = null,
        string? before = null,
        string? after = null,
        string? ipAddress = null,
        int statusCode = 200,
        DateTimeOffset? occurredAt = null)
    {
        if (string.IsNullOrWhiteSpace(action))
            throw new ArgumentException("action is required", nameof(action));
        if (string.IsNullOrWhiteSpace(entityType))
            throw new ArgumentException("entityType is required", nameof(entityType));

        return new AuditEntry(
            Guid.NewGuid(),
            occurredAt ?? DateTimeOffset.UtcNow,
            Trim(actorId, 64),
            Trim(actorName, 128),
            Trim(action, 256)!,
            Trim(entityType, 64)!,
            Trim(entityId, 128),
            Trim(before, 4000),
            Trim(after, 4000),
            Trim(ipAddress, 64),
            statusCode);
    }

    private static string? Trim(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var cleaned = new string(value.Where(c => !char.IsControl(c) || c == '\n' || c == '\t').ToArray()).Trim();
        return cleaned.Length <= max ? cleaned : cleaned[..max];
    }
}
