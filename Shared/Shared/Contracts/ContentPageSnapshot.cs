namespace OnlineShop.Shared.Contracts;

/// <summary>
/// Read side of Content. Advertising uses it to reject a campaign that targets a page
/// which does not exist or is not published.
/// </summary>
public sealed record ContentPageSnapshot(Guid PageId, string Slug, string Title, bool IsPublished);

/// <summary>A null result means the page does not exist in Content.</summary>
public interface IContentPageSnapshotReader
{
    Task<ContentPageSnapshot?> GetAsync(Guid pageId, CancellationToken cancellationToken = default);
}
