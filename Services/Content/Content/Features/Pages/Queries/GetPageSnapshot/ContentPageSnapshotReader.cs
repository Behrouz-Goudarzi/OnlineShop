using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Content.Domain;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Content.Features.Pages.Queries.GetPageSnapshot;

internal sealed class ContentPageSnapshotReader(IContentDbContext db) : IContentPageSnapshotReader
{
    public async Task<ContentPageSnapshot?> GetAsync(Guid pageId, CancellationToken cancellationToken = default)
    {
        if (pageId == Guid.Empty) return null;
        var id = new ContentPageId(pageId);
        var row = await db.Query<ContentPage>().AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new { x.Id, x.Slug, x.Title, x.Status })
            .FirstOrDefaultAsync(cancellationToken);
        return row is null
            ? null
            : new ContentPageSnapshot(row.Id.Value, row.Slug.Value, row.Title, row.Status == PublicationStatus.Published);
    }
}
