using Microsoft.AspNetCore.Http;
using OnlineShop.Services.Content.Domain;

namespace OnlineShop.Services.Content.Features.Pages.Commands.CreatePage;

internal static class CreatePageHandler
{
    internal static async Task<IResult> HandleAsync(IContentDbContext db, CreatePageRequest request, CancellationToken ct)
    { var page = ContentPage.Create(request.Title, request.Slug, request.Kind, request.Body, request.Summary, request.CoverImageUrl, request.SeoTitle, request.SeoDescription, request.Placement, request.ProductId, request.IsFeatured, request.SortOrder); db.Set<ContentPage>().Add(page); await db.SaveChangesAsync(ct); return Results.Created($"/api/admin/content/pages/{page.Id.Value}", PageResponse.From(page)); }
}
