using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Categories;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Categories.Queries.GetCategories;

internal sealed record CategoryListItem(Guid Id, string Name, string Slug, string Icon, string? ImageUrl,
    string? ImageAlternativeText, string? Description, Guid? ParentId, int DisplayOrder, bool IsActive);

internal static class GetCategoriesHandler
{
    internal static async Task<IResult> HandleAsync(ICatalogDbContext db, CancellationToken cancellationToken)
    {
        var items = await db.Query<Category>().OrderBy(category => category.DisplayOrder).ThenBy(category => category.Name)
            .Select(category => new CategoryListItem(category.Id.Value, category.Name, category.Slug.Value,
                category.Icon.Value, category.Image == null ? null : category.Image.Url,
                category.Image == null ? null : category.Image.AlternativeText, category.Description,
                category.ParentId.HasValue ? category.ParentId.Value.Value : null, category.DisplayOrder, category.IsActive))
            .ToListAsync(cancellationToken);
        return Results.Ok(items);
    }
}
