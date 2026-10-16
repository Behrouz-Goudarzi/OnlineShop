using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Content.Domain;
using OnlineShop.Services.Content.Persistence;

namespace OnlineShop.Services.Content.Features;

internal static class ContentEndpoints
{
    public static IEndpointRouteBuilder MapContentFeatureEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/content/pages/{slug}", GetPublishedBySlug).AllowAnonymous();
        endpoints.MapGet("/api/content/articles", GetPublishedArticles).AllowAnonymous();
        endpoints.MapGet("/api/admin/content/pages", ListPages).RequireAuthorization("BackOffice");
        endpoints.MapPost("/api/admin/content/pages", CreatePage).RequireAuthorization("BackOffice");
        endpoints.MapPut("/api/admin/content/pages/{id:guid}", UpdatePage).RequireAuthorization("BackOffice");
        endpoints.MapPost("/api/admin/content/pages/{id:guid}/publish", Publish).RequireAuthorization("BackOffice");
        endpoints.MapPost("/api/admin/content/pages/{id:guid}/unpublish", Unpublish).RequireAuthorization("BackOffice");
        endpoints.MapPost("/api/admin/content/pages/{id:guid}/archive", Archive).RequireAuthorization("BackOffice");
        return endpoints;
    }
    private static async Task<IResult> GetPublishedBySlug(ContentDbContext db, string slug, CancellationToken ct) => await db.Pages.AsNoTracking().Where(x => x.Slug.Value == slug.ToLower() && x.Status == PublicationStatus.Published).Select(Response.Selector).SingleOrDefaultAsync(ct) is { } page ? Results.Ok(page) : Results.NotFound();
    private static async Task<IResult> GetPublishedArticles(ContentDbContext db, ContentKind? kind, int page, int pageSize, CancellationToken ct)
    { page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 50); var query = db.Pages.AsNoTracking().Where(x => x.Status == PublicationStatus.Published && (kind == null || x.Kind == kind) && x.Kind != ContentKind.Page); var total = await query.CountAsync(ct); var items = await query.OrderByDescending(x => x.PublishedAt).Skip((page - 1) * pageSize).Take(pageSize).Select(Response.Selector).ToListAsync(ct); return Results.Ok(new PagedResponse(items, total, page, pageSize)); }
    private static async Task<IResult> ListPages(ContentDbContext db, CancellationToken ct) => Results.Ok(await db.Pages.AsNoTracking().OrderByDescending(x => x.UpdatedAt).Select(Response.Selector).ToListAsync(ct));
    private static async Task<IResult> CreatePage(ContentDbContext db, PageRequest request, CancellationToken ct) { var page = ContentPage.Create(request.Title, request.Slug, request.Kind, request.Body, request.Summary, request.CoverImageUrl, request.SeoTitle, request.SeoDescription); db.Pages.Add(page); await db.SaveChangesAsync(ct); return Results.Created($"/api/admin/content/pages/{page.Id.Value}", Response.From(page)); }
    private static async Task<IResult> UpdatePage(ContentDbContext db, Guid id, PageRequest request, CancellationToken ct) { var page = await db.Pages.SingleOrDefaultAsync(x => x.Id.Value == id, ct); if (page is null) return Results.NotFound(); page.Update(request.Title, request.Slug, request.Kind, request.Body, request.Summary, request.CoverImageUrl, request.SeoTitle, request.SeoDescription); await db.SaveChangesAsync(ct); return Results.Ok(Response.From(page)); }
    private static Task<IResult> ChangeStatus(ContentDbContext db, Guid id, Action<ContentPage> action, CancellationToken ct) => ChangeStatusCore(db, id, action, ct);
    private static async Task<IResult> ChangeStatusCore(ContentDbContext db, Guid id, Action<ContentPage> action, CancellationToken ct) { var page = await db.Pages.SingleOrDefaultAsync(x => x.Id.Value == id, ct); if (page is null) return Results.NotFound(); action(page); await db.SaveChangesAsync(ct); return Results.Ok(Response.From(page)); }
    private static Task<IResult> Publish(ContentDbContext db, Guid id, CancellationToken ct) => ChangeStatus(db, id, x => x.Publish(), ct);
    private static Task<IResult> Unpublish(ContentDbContext db, Guid id, CancellationToken ct) => ChangeStatus(db, id, x => x.Unpublish(), ct);
    private static Task<IResult> Archive(ContentDbContext db, Guid id, CancellationToken ct) => ChangeStatus(db, id, x => x.Archive(), ct);
    public sealed record PageRequest(string Title, string Slug, ContentKind Kind, string Body, string? Summary, string? CoverImageUrl, string? SeoTitle, string? SeoDescription);
    private sealed record PagedResponse(IReadOnlyList<Response> Items, int TotalCount, int Page, int PageSize);
    private sealed record Response(Guid Id, string Title, string Slug, ContentKind Kind, string Body, string? Summary, string? CoverImageUrl, string? SeoTitle, string? SeoDescription, PublicationStatus Status, DateTimeOffset? PublishedAt, DateTimeOffset UpdatedAt)
    { public static Response From(ContentPage x) => new(x.Id.Value, x.Title, x.Slug.Value, x.Kind, x.Body, x.Summary, x.CoverImageUrl, x.SeoTitle, x.SeoDescription, x.Status, x.PublishedAt, x.UpdatedAt); public static readonly System.Linq.Expressions.Expression<Func<ContentPage, Response>> Selector = x => new(x.Id.Value, x.Title, x.Slug.Value, x.Kind, x.Body, x.Summary, x.CoverImageUrl, x.SeoTitle, x.SeoDescription, x.Status, x.PublishedAt, x.UpdatedAt); }
}
