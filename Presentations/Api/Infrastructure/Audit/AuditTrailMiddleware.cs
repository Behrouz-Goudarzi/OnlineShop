using System.Security.Claims;
using OnlineShop.Services.Audit.Features.AuditEntries;

namespace OnlineShop.Api.Infrastructure.Audit;

/// <summary>
/// Records every successful mutating request made by a back-office role. This is an access
/// trail (who changed what, when, from where), not a field-level diff: the before/after values
/// stay null until a slice opts into passing them through <see cref="IAuditWriter"/> directly.
///
/// A failure to write never affects the response, per D-19.
/// </summary>
internal sealed class AuditTrailMiddleware(RequestDelegate next, ILogger<AuditTrailMiddleware> logger)
{
    private static readonly HashSet<string> MutatingMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        HttpMethods.Post, HttpMethods.Put, HttpMethods.Patch, HttpMethods.Delete
    };

    private static readonly string[] BackOfficeRoles = ["Admin", "BackOffice", "Warehouse"];

    internal static bool ShouldRecord(HttpContext context, out string? actorId, out string? actorName)
    {
        actorId = null;
        actorName = null;

        var request = context.Request;
        if (!MutatingMethods.Contains(request.Method)) return false;
        if (!request.Path.StartsWithSegments("/api")) return false;
        // Sign-in and token traffic is noisy and already covered by the auth logs.
        if (request.Path.StartsWithSegments("/api/auth")) return false;

        var user = context.User;
        if (user.Identity?.IsAuthenticated != true) return false;
        if (!user.IsInRole("Admin") && !user.IsInRole("BackOffice") && !user.IsInRole("Warehouse")) return false;

        actorId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        actorName = user.Identity.Name;
        return true;
    }

    internal static string EntityTypeFor(PathString path)
    {
        // /api/admin/catalog/products/{id}/price -> catalog
        // /api/inventory/adjustments              -> inventory
        var segments = path.Value?.Split('/', StringSplitOptions.RemoveEmptyEntries) ?? [];
        var start = segments.Length > 1 && segments[1].Equals("admin", StringComparison.OrdinalIgnoreCase) ? 2 : 1;
        return start < segments.Length ? segments[start].ToLowerInvariant() : "unknown";
    }

    internal static string? EntityIdFor(PathString path)
    {
        foreach (var segment in path.Value?.Split('/', StringSplitOptions.RemoveEmptyEntries) ?? [])
            if (Guid.TryParse(segment, out var id)) return id.ToString();
        return null;
    }

    public async Task InvokeAsync(HttpContext context, IAuditWriter writer)
    {
        await next(context);

        if (!ShouldRecord(context, out var actorId, out var actorName)) return;
        if (context.Response.StatusCode is < 200 or >= 400) return;

        try
        {
            await writer.RecordAsync(
                action: $"{context.Request.Method} {context.Request.Path}",
                entityType: EntityTypeFor(context.Request.Path),
                entityId: EntityIdFor(context.Request.Path),
                actorId: actorId,
                actorName: actorName,
                ipAddress: context.Connection.RemoteIpAddress?.ToString(),
                statusCode: context.Response.StatusCode,
                cancellationToken: CancellationToken.None);
        }
        catch (Exception exception)
        {
            // The writer already swallows its own failures; this is the last safety net.
            logger.LogError(exception, "Audit trail middleware failed for {Path}", context.Request.Path);
        }
    }

    internal static IReadOnlyList<string> Roles => BackOfficeRoles;
}
