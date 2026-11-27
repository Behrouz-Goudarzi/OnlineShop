using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Engagement.Domain;
using OnlineShop.Services.Engagement.Domain.StronglyTypeds;
using OnlineShop.Services.Engagement.Persistence;

namespace OnlineShop.Services.Engagement.Features.Contact;

internal static class ContactEndpoints
{
    internal static IEndpointRouteBuilder MapContactEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/contact/messages", AddAsync).AllowAnonymous().RequireRateLimiting("public-write");
        endpoints.MapGet("/api/admin/contact/messages", ListAsync).RequireAuthorization("BackOffice");
        endpoints.MapPut("/api/admin/contact/messages/{messageId:guid}", HandleAsync).RequireAuthorization("BackOffice");
        return endpoints;
    }

    private static async Task<IResult> AddAsync(IEngagementDbContext db, ContactMessageRequest request, CancellationToken ct)
    {
        var message = ContactMessage.Create(request.Name, request.Phone, request.Email, request.Subject, request.Text);
        db.Set<ContactMessage>().Add(message);
        await db.SaveChangesAsync(ct);
        return Results.Ok(new ContactMessageReceipt(message.Id.Value, message.CreatedAt));
    }

    private static async Task<IResult> ListAsync(IEngagementDbContext db, bool? handled, CancellationToken ct)
    {
        var query = db.Query<ContactMessage>();
        if (handled is not null) query = query.Where(x => x.IsHandled == handled);
        return Results.Ok(await query
            .OrderByDescending(x => x.CreatedAt)
            .Take(200)
            .Select(x => new ContactMessageResponse(x.Id.Value, x.Name, x.Phone, x.Email, x.Subject, x.Text, x.IsHandled, x.CreatedAt))
            .ToListAsync(ct));
    }

    private static async Task<IResult> HandleAsync(IEngagementDbContext db, Guid messageId, HandleContactMessageRequest request, CancellationToken ct)
    {
        var message = await db.Set<ContactMessage>().SingleOrDefaultAsync(x => x.Id == new ContactMessageId(messageId), ct)
            ?? throw new KeyNotFoundException("پیام پیدا نشد.");
        message.SetHandled(request.Handled);
        await db.SaveChangesAsync(ct);
        return Results.Ok(new ContactMessageResponse(message.Id.Value, message.Name, message.Phone, message.Email,
            message.Subject, message.Text, message.IsHandled, message.CreatedAt));
    }
}

internal sealed record ContactMessageRequest(string Name, string? Phone, string? Email, string? Subject, string Text);
internal sealed record HandleContactMessageRequest(bool Handled);
internal sealed record ContactMessageReceipt(Guid Id, DateTimeOffset CreatedAt);
internal sealed record ContactMessageResponse(Guid Id, string Name, string? Phone, string? Email, string? Subject,
    string Text, bool IsHandled, DateTimeOffset CreatedAt);
