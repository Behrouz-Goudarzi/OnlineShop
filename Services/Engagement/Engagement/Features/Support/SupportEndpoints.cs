using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OnlineShop.Services.Engagement.Domain;
using OnlineShop.Services.Engagement.Persistence;

namespace OnlineShop.Services.Engagement.Features.Support;

internal static class SupportEndpoints
{
    internal static void MapSupportEndpoints(IEndpointRouteBuilder endpoints)
    {
        Map(endpoints.MapGroup("/api/support").RequireAuthorization("Customer"), false);
        Map(endpoints.MapGroup("/api/admin/support").RequireAuthorization("BackOffice"), true);
    }

    private static void Map(RouteGroupBuilder group, bool staff)
    {
        group.MapGet("/", async (HttpContext context, IEngagementDbContext db, int? page, CancellationToken ct) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(await Visible(db.Query<SupportConversation>(), context.User, staff)
                .OrderByDescending(item => item.UpdatedAt).ThenBy(item => item.Id)
                .Skip(Offset(page)).Take(30)
                .Select(item => new { item.Id, item.Subject, item.Closed, item.UpdatedAt }).ToListAsync(ct));
        });
        group.MapGet("/{id:guid}", async (HttpContext context, IEngagementDbContext db, Guid id, int? page, CancellationToken ct) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var conversation = await Visible(db.Query<SupportConversation>(), context.User, staff)
                .Where(item => item.Id == id)
                .Select(item => new { item.Id, item.Subject, item.Closed }).SingleOrDefaultAsync(ct);
            if (conversation is null) return Results.NotFound();
            var messages = await db.Query<SupportMessage>().Where(item => item.ConversationId == id)
                .OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id)
                .Skip(Offset(page)).Take(31)
                .Select(item => new { item.Id, item.Staff, item.Text, item.CreatedAt }).ToListAsync(ct);
            return Results.Ok(new { conversation.Id, conversation.Subject, conversation.Closed, HasOlder = messages.Count > 30, Messages = messages.Take(30).Reverse() });
        });
        group.MapPost("/{id:guid}/messages", async (ClaimsPrincipal user, IEngagementDbContext db, IConfiguration config, ILoggerFactory logs, Guid id, ReplyRequest request, CancellationToken ct) =>
        {
            if (!Valid(request.Text, 2000)) return Results.BadRequest();
            var conversation = await Visible(db.Set<SupportConversation>(), user, staff).SingleOrDefaultAsync(item => item.Id == id, ct);
            if (conversation is null) return Results.NotFound();
            if (conversation.Closed) return Results.Conflict();
            conversation.Reply(UserId(user), staff, request.Text);
            db.Set<SupportMessage>().Add(conversation.Messages[^1]);
            var result = await Save(db, ct);
            if (!staff && result is IStatusCodeHttpResult { StatusCode: 204 }) await SupportPush.NotifyAsync(db, config, logs);
            return result;
        }).RequireRateLimiting("public-write");
        if (staff)
        {
            SupportPush.Map(group);
            group.MapGet("/latest-customer-message", async (HttpContext context, IEngagementDbContext db, CancellationToken ct) =>
            {
                context.Response.Headers.CacheControl = "no-store";
                var id = await db.Query<SupportMessage>().Where(item => !item.Staff)
                    .OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id)
                    .Select(item => (Guid?)item.Id).FirstOrDefaultAsync(ct);
                return Results.Ok(new { id });
            });
            group.MapPut("/{id:guid}/status", async (IEngagementDbContext db, Guid id, StatusRequest request, CancellationToken ct) =>
            {
                var conversation = await db.Set<SupportConversation>().SingleOrDefaultAsync(item => item.Id == id, ct);
                if (conversation is null) return Results.NotFound();
                conversation.SetClosed(request.Closed);
                return await Save(db, ct);
            });
        }
        else
        {
            group.MapPost("/", async (ClaimsPrincipal user, IEngagementDbContext db, IConfiguration config, ILoggerFactory logs, StartRequest request, CancellationToken ct) =>
            {
                if (!Valid(request.Subject, 200) || !Valid(request.Text, 2000)) return Results.BadRequest();
                var conversation = SupportConversation.Start(UserId(user), request.Subject, request.Text);
                db.Set<SupportConversation>().Add(conversation);
                await db.SaveChangesAsync(ct);
                await SupportPush.NotifyAsync(db, config, logs);
                return Results.Ok(new { conversation.Id });
            }).RequireRateLimiting("public-write");
        }
    }

    private static async Task<IResult> Save(IEngagementDbContext db, CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return Results.Conflict(); }
        return Results.NoContent();
    }

    private static bool Valid(string? value, int max) => value?.Trim().Length is > 0 && value.Length <= max;
    private static int Offset(int? page) => (Math.Clamp(page ?? 1, 1, 10000) - 1) * 30;
    private static Guid UserId(ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException());
    private static IQueryable<SupportConversation> Visible(IQueryable<SupportConversation> query, ClaimsPrincipal user, bool staff)
    {
        if (staff) return query;
        var id = UserId(user);
        return query.Where(item => item.CustomerId == id);
    }

    private sealed record StartRequest(string Subject, string Text);
    private sealed record ReplyRequest(string Text);
    private sealed record StatusRequest(bool Closed);
}
