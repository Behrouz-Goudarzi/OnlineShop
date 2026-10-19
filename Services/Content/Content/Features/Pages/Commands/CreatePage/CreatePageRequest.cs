using OnlineShop.Services.Content.Domain;

namespace OnlineShop.Services.Content.Features.Pages.Commands.CreatePage;

public sealed record CreatePageRequest(string Title, string Slug, ContentKind Kind, string Body, string? Summary, string? CoverImageUrl, string? SeoTitle, string? SeoDescription, PagePlacement Placement = PagePlacement.General, Guid? ProductId = null, bool IsFeatured = false, int SortOrder = 0);
