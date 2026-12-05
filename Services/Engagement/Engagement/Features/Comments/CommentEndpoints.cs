using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Engagement.Domain;
using OnlineShop.Services.Engagement.Domain.StronglyTypeds;
using OnlineShop.Services.Engagement.Persistence;

namespace OnlineShop.Services.Engagement.Features.Comments;

internal static class CommentEndpoints
{
    internal static IEndpointRouteBuilder MapCommentEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/products/{productId:guid}/comments", GetAsync).AllowAnonymous();
        endpoints.MapPost("/api/products/{productId:guid}/comments", AddAsync).RequireAuthorization("Customer");
        endpoints.MapGet("/api/admin/comments", GetAllAsync).RequireAuthorization("BackOffice");
        endpoints.MapPut("/api/admin/comments/{commentId:guid}", ModerateAsync).RequireAuthorization("BackOffice");
        return endpoints;
    }

    private static CustomerId UserId(ClaimsPrincipal user) => CustomerId.From(Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException()));
    private static async Task<IResult> GetAsync(IEngagementDbContext db, Guid productId, CancellationToken ct,
        int skip = 0, int take = 20)
    {
        var offset = Math.Max(0, skip);
        var pageSize = Math.Clamp(take, 1, 50);
        var comments = await db.Query<ProductComment>()
            .Where(x => x.ProductId == CatalogProductId.From(productId) && x.IsApproved)
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Skip(offset)
            .Take(pageSize)
            .Select(x => new CommentResponse(x.Id.Value, x.ProductId.Value, x.DisplayName, x.Text, x.CreatedAt,
                x.IsApproved))
            .ToListAsync(ct);
        return Results.Ok(comments);
    }
    private static async Task<IResult> AddAsync(IEngagementDbContext db, ClaimsPrincipal user, Guid productId, CommentRequest request, CancellationToken ct)
    {
        var comment = ProductComment.Create(UserId(user), CatalogProductId.From(productId), user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue(ClaimTypes.Email) ?? "کاربر فروشگاه", request.Text);
        db.Set<ProductComment>().Add(comment); await db.SaveChangesAsync(ct);
        return Results.Ok(new CommentResponse(comment.Id.Value, comment.ProductId.Value, comment.DisplayName, comment.Text, comment.CreatedAt, comment.IsApproved));
    }
    private static async Task<IResult> GetAllAsync(IEngagementDbContext db, CancellationToken ct) => Results.Ok(await db.Query<ProductComment>().OrderByDescending(x => x.CreatedAt).Select(x => new CommentResponse(x.Id.Value, x.ProductId.Value, x.DisplayName, x.Text, x.CreatedAt, x.IsApproved)).ToListAsync(ct));
    private static async Task<IResult> ModerateAsync(IEngagementDbContext db, Guid commentId, ModerateCommentRequest request, CancellationToken ct)
    {
        var comment = await db.Set<ProductComment>().SingleOrDefaultAsync(x => x.Id == new CommentId(commentId), ct) ?? throw new KeyNotFoundException("نظر پیدا نشد.");
        comment.Moderate(request.Approved); await db.SaveChangesAsync(ct);
        return Results.Ok(new CommentResponse(comment.Id.Value, comment.ProductId.Value, comment.DisplayName, comment.Text, comment.CreatedAt, comment.IsApproved));
    }
}

internal sealed record CommentRequest(string Text);
internal sealed record ModerateCommentRequest(bool Approved);
internal sealed record CommentResponse(Guid Id, Guid ProductId, string DisplayName, string Text, DateTimeOffset CreatedAt, bool IsApproved);
