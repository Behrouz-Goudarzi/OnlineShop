namespace OnlineShop.Services.Audit.Features.AuditEntries;

/// <summary>
/// Records an administrative action. Implementations must never throw into the caller's
/// request path: a failed audit write is logged and swallowed so a business operation is not
/// rolled back because the trail could not be written (D-19).
/// </summary>
public interface IAuditWriter
{
    Task RecordAsync(
        string action,
        string entityType,
        string? entityId = null,
        string? actorId = null,
        string? actorName = null,
        string? before = null,
        string? after = null,
        string? ipAddress = null,
        int statusCode = 200,
        CancellationToken cancellationToken = default);
}
