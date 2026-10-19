using OnlineShop.Services.Content.Domain;

namespace OnlineShop.Services.Content.Features.Pages;

internal sealed record PageResponse(Guid Id, string Title, string Slug, ContentKind Kind, string Body, string? Summary, string? CoverImageUrl, string? SeoTitle, string? SeoDescription, PagePlacement Placement, Guid? ProductId, bool IsFeatured, int SortOrder, PublicationStatus Status, DateTimeOffset? PublishedAt, DateTimeOffset UpdatedAt)
{
    internal static PageResponse From(ContentPage page) => new(page.Id.Value, page.Title, page.Slug.Value, page.Kind, page.Body, page.Summary, page.CoverImageUrl, page.SeoTitle, page.SeoDescription, page.Placement, page.ProductId, page.IsFeatured, page.SortOrder, page.Status, page.PublishedAt, page.UpdatedAt);
    internal static readonly System.Linq.Expressions.Expression<Func<ContentPage, PageResponse>> Selector = page => new(page.Id.Value, page.Title, page.Slug.Value, page.Kind, page.Body, page.Summary, page.CoverImageUrl, page.SeoTitle, page.SeoDescription, page.Placement, page.ProductId, page.IsFeatured, page.SortOrder, page.Status, page.PublishedAt, page.UpdatedAt);
}

internal sealed record PagedPages(IReadOnlyList<PageResponse> Items, int TotalCount, int Page, int PageSize);
