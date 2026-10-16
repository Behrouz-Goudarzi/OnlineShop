namespace OnlineShop.Services.Catalog.Features.Categories.Commands.CreateCategory;

internal sealed record CreateCategoryRequest(string Name, string Slug, string Icon, string? ImageUrl = null,
    string? ImageAlternativeText = null, string? Description = null, Guid? ParentId = null, int DisplayOrder = 0);
