using OnlineShop.Services.Content.Domain;

namespace OnlineShop.Services.Content.Features.Stories;

internal sealed record StorySlideItem(Guid Id, string Kind, string MediaUrl, string? Caption, int DurationSeconds, int SortOrder);
internal sealed record StorySummary(Guid Id, string Slug, string Title, string? Summary, string? CoverImageUrl, string? MusicUrl, int SlideCount, IReadOnlyList<Guid> ProductIds, int SortOrder);
internal sealed record StoryDetail(Guid Id, string Slug, string Title, string? Summary, string? CoverImageUrl, string? MusicUrl, string Status, string StatusTitle,
    int SortOrder, IReadOnlyList<StorySlideItem> Slides, IReadOnlyList<Guid> ProductIds);
internal sealed record StorySlideRequest(string Kind, string MediaUrl, string? Caption, int DurationSeconds);
internal sealed record StoryRequest(string Title, string Slug, string? Summary, string? CoverImageUrl, string? MusicUrl, int SortOrder,
    IReadOnlyList<StorySlideRequest>? Slides, IReadOnlyList<Guid>? ProductIds);

internal static class StoryMapper
{
    internal static StoryDetail ToDetail(Story story) => new(
        story.Id.Value,
        story.Slug.Value,
        story.Title,
        story.Summary,
        story.CoverImageUrl,
        story.MusicUrl,
        story.Status.ToString(),
        story.Status switch
        {
            PublicationStatus.Published => "منتشرشده",
            PublicationStatus.Archived => "بایگانی‌شده",
            _ => "پیش‌نویس"
        },
        story.SortOrder,
        story.Slides.OrderBy(slide => slide.SortOrder)
            .Select(slide => new StorySlideItem(slide.Id, slide.Kind.ToString(), slide.MediaUrl, slide.Caption, slide.DurationSeconds, slide.SortOrder))
            .ToArray(),
        story.Products.OrderBy(product => product.SortOrder).Select(product => product.ProductId).ToArray());

    internal static StorySummary ToSummary(Story story) => new(
        story.Id.Value, story.Slug.Value, story.Title, story.Summary, story.CoverImageUrl, story.MusicUrl,
        story.Slides.Count, story.Products.OrderBy(product => product.SortOrder).Select(product => product.ProductId).ToArray(), story.SortOrder);

    internal static StorySlideDraft ToDraft(StorySlideRequest request)
    {
        var kind = string.Equals(request.Kind, nameof(StorySlideKind.Video), StringComparison.OrdinalIgnoreCase)
            ? StorySlideKind.Video
            : StorySlideKind.Image;
        return new StorySlideDraft(kind, request.MediaUrl, request.Caption, request.DurationSeconds);
    }
}
