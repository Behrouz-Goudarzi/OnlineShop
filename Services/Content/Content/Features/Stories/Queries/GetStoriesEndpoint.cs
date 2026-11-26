using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Content.Domain;
using OnlineShop.Services.Content.Persistence;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Content.Features.Stories.Queries;

internal static class GetStoriesEndpoint
{
    internal static IEndpointRouteBuilder MapGetStoriesEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/stories", async (IContentDbContext db, CancellationToken ct) =>
        {
            var stories = await db.Query<Story>()
                .AsNoTracking()
                .Include(story => story.Slides)
                .Include(story => story.Products)
                .Where(story => story.Status == PublicationStatus.Published)
                .OrderBy(story => story.SortOrder)
                .ThenByDescending(story => story.PublishedAt)
                .Take(30)
                .ToListAsync(ct);
            return Results.Ok(stories.Select(StoryMapper.ToSummary).ToArray());
        }).WithName("GetStories").AllowAnonymous();

        endpoints.MapGet("/api/stories/{slug}", async (string slug, IContentDbContext db, CancellationToken ct) =>
        {
            var story = await db.Query<Story>()
                .AsNoTracking()
                .Include(item => item.Slides)
                .Include(item => item.Products)
                .FirstOrDefaultAsync(item => item.Slug == ContentSlug.Create(slug) && item.Status == PublicationStatus.Published, ct);
            return story is null ? Results.NotFound() : Results.Ok(StoryMapper.ToDetail(story));
        }).WithName("GetStory").AllowAnonymous();

        endpoints.MapGet("/api/stories/by-product/{productId:guid}", async (Guid productId, IContentDbContext db, CancellationToken ct) =>
        {
            var stories = await db.Query<Story>()
                .AsNoTracking()
                .Include(story => story.Slides)
                .Include(story => story.Products)
                .Where(story => story.Status == PublicationStatus.Published && story.Products.Any(product => product.ProductId == productId))
                .OrderBy(story => story.SortOrder)
                .Take(6)
                .ToListAsync(ct);
            return Results.Ok(stories.Select(StoryMapper.ToSummary).ToArray());
        }).WithName("GetStoriesByProduct").AllowAnonymous();

        return endpoints;
    }
}
