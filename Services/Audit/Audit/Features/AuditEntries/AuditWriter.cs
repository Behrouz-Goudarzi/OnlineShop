using Microsoft.Extensions.Logging;
using OnlineShop.Services.Audit.Domain;
using OnlineShop.Services.Audit.Persistence;

namespace OnlineShop.Services.Audit.Features.AuditEntries;

internal sealed class AuditWriter(IAuditDbContext db, ILogger<AuditWriter> logger) : IAuditWriter
{
    public async Task RecordAsync(
        string action,
        string entityType,
        string? entityId = null,
        string? actorId = null,
        string? actorName = null,
        string? before = null,
        string? after = null,
        string? ipAddress = null,
        int statusCode = 200,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var entry = AuditEntry.Create(action, entityType, entityId, actorId, actorName, before, after, ipAddress, statusCode);
            db.Set<AuditEntry>().Add(entry);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            // Never break the business request because the trail failed; surface it for operators.
            logger.LogError(exception, "Audit write failed for {Action} on {EntityType}", action, entityType);
        }
    }
}
