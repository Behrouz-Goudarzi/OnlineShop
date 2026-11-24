using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Categories;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Categories.Queries.GetCategories;

internal sealed record CategoryListItem(Guid Id, string Name, string Slug, string Icon, string? ImageUrl,
    string? ImageAlternativeText, string? Description, Guid? ParentId, int DisplayOrder, bool IsActive);

internal static class GetCategoriesHandler
{
    /// <summary>Storefront navigation: only active categories are published.</summary>
    internal static async Task<IResult> HandlePublicAsync(ICatalogDbContext db, CancellationToken cancellationToken) =>
        Results.Ok(await Project(db.Query<Category>().Where(category => category.IsActive), cancellationToken));

    /// <summary>Back-office list: active and inactive categories, so they can be edited.</summary>
    internal static async Task<IResult> HandleAdminAsync(ICatalogDbContext db, CancellationToken cancellationToken) =>
        Results.Ok(await Project(db.Query<Category>(), cancellationToken));

    private static Task<List<CategoryListItem>> Project(IQueryable<Category> query, CancellationToken cancellationToken) =>
        query.OrderBy(category => category.DisplayOrder).ThenBy(category => category.Name)
            .Select(category => new CategoryListItem(category.Id.Value, category.Name, category.Slug.Value,
                category.Icon.Value, category.Image == null ? null : category.Image.Url,
                category.Image == null ? null : category.Image.AlternativeText, category.Description,
                category.ParentId.HasValue ? category.ParentId.Value.Value : null, category.DisplayOrder, category.IsActive))
            .ToListAsync(cancellationToken);
}
