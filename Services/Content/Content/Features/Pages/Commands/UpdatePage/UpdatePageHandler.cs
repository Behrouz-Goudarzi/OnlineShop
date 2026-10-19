using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Content.Domain;
using OnlineShop.Services.Content.Features.Pages.Commands.CreatePage;

namespace OnlineShop.Services.Content.Features.Pages.Commands.UpdatePage;

internal static class UpdatePageHandler
{
    internal static async Task<IResult> HandleAsync(Guid id, IContentDbContext db, CreatePageRequest request, CancellationToken ct)
    { var page = await db.Set<ContentPage>().SingleOrDefaultAsync(x => x.Id == new ContentPageId(id), ct); if (page is null) return Results.NotFound(); page.Update(request.Title, request.Slug, request.Kind, request.Body, request.Summary, request.CoverImageUrl, request.SeoTitle, request.SeoDescription, request.Placement, request.ProductId, request.IsFeatured, request.SortOrder); await db.SaveChangesAsync(ct); return Results.Ok(PageResponse.From(page)); }
}
