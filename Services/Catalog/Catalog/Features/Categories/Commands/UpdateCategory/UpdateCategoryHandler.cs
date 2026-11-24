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
        if (request.ParentId is { } parentId)
            await EnsureParentIsValidAsync(new CategoryId(parentId), category.Id, db, cancellationToken);

        category.Rename(request.Name); category.ChangeSlug(request.Slug); category.ChangeIcon(request.Icon);
        category.ChangeDescription(request.Description); category.ChangeDisplayOrder(request.DisplayOrder);
        category.MoveTo(request.ParentId.HasValue ? new CategoryId(request.ParentId.Value) : null);
        if (string.IsNullOrWhiteSpace(request.ImageUrl)) category.RemoveImage(); else category.SetImage(request.ImageUrl, request.ImageAlternativeText);
        if (request.IsActive) category.Activate(); else category.Deactivate();
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new { category.Id.Value });
    }

    /// <summary>Rejects a missing parent and any move that would create a cycle in the category tree.</summary>
    private static async Task EnsureParentIsValidAsync(CategoryId parentId, CategoryId categoryId,
        ICatalogDbContext db, CancellationToken cancellationToken)
    {
        var exists = await db.Query<Category>().AsNoTracking()
            .AnyAsync(category => category.Id == parentId, cancellationToken);
        if (!exists) throw new KeyNotFoundException("Parent category not found.");

        var cursor = await db.Query<Category>().AsNoTracking()
            .Where(category => category.Id == parentId)
            .Select(category => category.ParentId)
            .FirstAsync(cancellationToken);

        for (var depth = 0; cursor is { } current && depth < 64; depth++)
        {
            if (current == categoryId)
                throw new InvalidOperationException("A category cannot be moved under one of its own descendants.");

            cursor = await db.Query<Category>().AsNoTracking()
                .Where(category => category.Id == current)
                .Select(category => category.ParentId)
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}
