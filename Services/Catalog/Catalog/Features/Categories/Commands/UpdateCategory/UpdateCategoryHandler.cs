using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Categories;
using OnlineShop.Services.Catalog.Domain.Categories.StronglyTypeds;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Categories.Commands.UpdateCategory;

internal static class UpdateCategoryHandler
{
    internal static async Task<IResult> HandleAsync(Guid categoryId, UpdateCategoryRequest request, ICatalogDbContext db, CancellationToken cancellationToken)
    {
        var category = await db.Set<Category>().FirstOrDefaultAsync(item => item.Id == new CategoryId(categoryId), cancellationToken)
            ?? throw new KeyNotFoundException("Category not found.");
        category.Rename(request.Name); category.ChangeSlug(request.Slug); category.ChangeIcon(request.Icon);
        category.ChangeDescription(request.Description); category.ChangeDisplayOrder(request.DisplayOrder);
        category.MoveTo(request.ParentId.HasValue ? new CategoryId(request.ParentId.Value) : null);
        if (string.IsNullOrWhiteSpace(request.ImageUrl)) category.RemoveImage(); else category.SetImage(request.ImageUrl, request.ImageAlternativeText);
        if (request.IsActive) category.Activate(); else category.Deactivate();
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new { category.Id.Value });
    }
}
