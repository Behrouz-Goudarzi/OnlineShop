using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Content.Domain;
using OnlineShop.Services.Content.Persistence;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Content.Features.Stories.Commands;

internal static class StoryEndpoints
{
    internal static IEndpointRouteBuilder MapStoryAdminEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("/api/admin/stories").RequireAuthorization("BackOffice");

        admin.MapGet("", async (IContentDbContext db, CancellationToken ct) =>
        {
            var stories = await db.Query<Story>()
                .AsNoTracking()
                .Include(story => story.Slides)
                .Include(story => story.Products)
                .OrderBy(story => story.SortOrder)
                .ThenByDescending(story => story.UpdatedAt)
                .ToListAsync(ct);
            return Results.Ok(stories.Select(StoryMapper.ToDetail).ToArray());
        }).WithName("GetAdminStories");

        admin.MapPost("", async (StoryRequest request, IContentDbContext db, CancellationToken ct) =>
        {
            var slug = ContentSlug.Create(request.Slug);
            if (await db.Query<Story>().AnyAsync(item => item.Slug == slug, ct))
                return Results.Problem("این نشانی برای استوری دیگری ثبت شده است؛ نشانی دیگری انتخاب کنید.",
                    statusCode: StatusCodes.Status409Conflict);

            var story = Story.Create(request.Title, request.Slug, request.Summary, request.CoverImageUrl, request.MusicUrl, request.SortOrder);
            Apply(story, request);
            db.Set<Story>().Add(story);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/admin/stories/{story.Id.Value}", StoryMapper.ToDetail(story));
        }).WithName("CreateStory");

        admin.MapPut("/{storyId:guid}", async (Guid storyId, StoryRequest request, IContentDbContext db, CancellationToken ct) =>
        {
            var story = await LoadAsync(db, storyId, ct);
            var slug = ContentSlug.Create(request.Slug);
            if (await db.Query<Story>().AnyAsync(item => item.Slug == slug && item.Id != story.Id, ct))
                return Results.Problem("این نشانی برای استوری دیگری ثبت شده است؛ نشانی دیگری انتخاب کنید.",
                    statusCode: StatusCodes.Status409Conflict);

            story.Update(request.Title, request.Slug, request.Summary, request.CoverImageUrl, request.MusicUrl, request.SortOrder);
            Apply(story, request);
            await db.SaveChangesAsync(ct);
            return Results.Ok(StoryMapper.ToDetail(story));
        }).WithName("UpdateStory");

        admin.MapPost("/{storyId:guid}/publish", async (Guid storyId, IContentDbContext db, CancellationToken ct) =>
        {
            var story = await LoadAsync(db, storyId, ct);
            story.Publish();
            await db.SaveChangesAsync(ct);
            return Results.Ok(StoryMapper.ToDetail(story));
        }).WithName("PublishStory");

        admin.MapPost("/{storyId:guid}/archive", async (Guid storyId, IContentDbContext db, CancellationToken ct) =>
        {
            var story = await LoadAsync(db, storyId, ct);
            story.Archive();
            await db.SaveChangesAsync(ct);
            return Results.Ok(StoryMapper.ToDetail(story));
        }).WithName("ArchiveStory");

        return endpoints;
    }

    private static void Apply(Story story, StoryRequest request)
    {
        story.ReplaceSlides((request.Slides ?? []).Select(StoryMapper.ToDraft));
        story.ReplaceProducts(request.ProductIds ?? []);
    }

    private static async Task<Story> LoadAsync(IContentDbContext db, Guid storyId, CancellationToken ct) =>
        await db.Set<Story>()
            .Include(item => item.Slides)
            .Include(item => item.Products)
            .FirstOrDefaultAsync(item => item.Id == new StoryId(storyId), ct)
        ?? throw new KeyNotFoundException("استوری موردنظر پیدا نشد.");
}
