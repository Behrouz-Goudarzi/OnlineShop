namespace OnlineShop.Services.Catalog.Features.Categories.Commands.UpdateCategory;

internal sealed record UpdateCategoryRequest(string Name, string Slug, string Icon, string? ImageUrl = null,
    string? ImageAlternativeText = null, string? Description = null, Guid? ParentId = null, int DisplayOrder = 0, bool IsActive = true);
