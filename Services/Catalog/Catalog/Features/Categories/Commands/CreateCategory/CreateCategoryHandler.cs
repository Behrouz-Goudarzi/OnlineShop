using Microsoft.AspNetCore.Http;
using OnlineShop.Services.Catalog.Domain.Categories;
using OnlineShop.Services.Catalog.Domain.Categories.StronglyTypeds;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Categories.Commands.CreateCategory;

internal static class CreateCategoryHandler
{
    internal static async Task<IResult> HandleAsync(CreateCategoryRequest request, ICatalogDbContext db, CancellationToken cancellationToken)
    {
        var category = Category.Create(request.Name, request.Slug, request.Icon, request.ImageUrl,
            request.ImageAlternativeText, request.Description,
            request.ParentId.HasValue ? new CategoryId(request.ParentId.Value) : null, request.DisplayOrder);
        db.Set<Category>().Add(category);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/catalog/categories/{category.Id.Value}", new { category.Id.Value });
    }
}
