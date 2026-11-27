using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Audit.Persistence;

namespace OnlineShop.Services.Audit.Features.AuditEntries.Queries.ListAuditEntries;

public sealed record AuditEntryDto(
    Guid Id,
    DateTimeOffset OccurredAt,
    string? ActorId,
    string? ActorName,
    string Action,
    string EntityType,
    string? EntityId,
    string? Before,
    string? After,
    string? IpAddress,
    int StatusCode);

public sealed record AuditPage(IReadOnlyList<AuditEntryDto> Items, int TotalCount, int Page, int PageSize);

public sealed record ListAuditEntriesQuery(
    int Page = 1,
    int PageSize = 50,
    string? EntityType = null,
    string? ActorId = null,
    DateTimeOffset? From = null,
    DateTimeOffset? To = null);

internal static class ListAuditEntriesHandler
{
    /// <summary>Upper bound so a client cannot ask for the whole table in one request.</summary>
    internal const int MaxPageSize = 200;

    internal static async Task<AuditPage> HandleAsync(IAuditDbContext db, ListAuditEntriesQuery query, CancellationToken ct)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > MaxPageSize ? 50 : query.PageSize;

        var entries = db.Query<Domain.AuditEntry>();

        if (!string.IsNullOrWhiteSpace(query.EntityType))
        {
            var entityType = query.EntityType.Trim();
            entries = entries.Where(entry => entry.EntityType == entityType);
        }

        if (!string.IsNullOrWhiteSpace(query.ActorId))
        {
            var actorId = query.ActorId.Trim();
            entries = entries.Where(entry => entry.ActorId == actorId);
        }

        if (query.From is { } from) entries = entries.Where(entry => entry.OccurredAt >= from);
        if (query.To is { } to) entries = entries.Where(entry => entry.OccurredAt <= to);

        var totalCount = await entries.CountAsync(ct);
        var items = await entries
            .OrderByDescending(entry => entry.OccurredAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(entry => new AuditEntryDto(
                entry.Id, entry.OccurredAt, entry.ActorId, entry.ActorName, entry.Action,
                entry.EntityType, entry.EntityId, entry.Before, entry.After, entry.IpAddress, entry.StatusCode))
            .ToListAsync(ct);

        return new AuditPage(items, totalCount, page, pageSize);
    }
}
