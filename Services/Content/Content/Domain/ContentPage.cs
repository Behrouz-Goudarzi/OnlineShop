using OnlineShop.Shared.Kernel;
using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Content.Domain;

public enum ContentKind { Page = 1, Blog = 2, News = 3, Magazine = 4 }
public enum PublicationStatus { Draft = 1, Published = 2, Archived = 3 }
public enum PagePlacement { General = 1, Home = 2, Product = 3, About = 4, Contact = 5, Faq = 6, Policies = 7, Shipping = 8 }

public readonly record struct ContentPageId(Guid Value) : IStronglyTypedId<Guid>
{
    public static ContentPageId New() => new(Guid.NewGuid());
    public static ContentPageId Parse(string value) => Guid.TryParse(value, out var id) ? new(id) : throw new FormatException("شناسه صفحه معتبر نیست.");
    public static explicit operator Guid(ContentPageId id) => id.Value;
}

public sealed record ContentSlug
{
    public string Value { get; }
    private ContentSlug(string value) => Value = value;
    public static ContentSlug Create(string value)
    {
        var slug = Guard.NotEmpty(value, nameof(value)).Trim('/').ToLowerInvariant();
        if (slug.Length is 0 or > 160 || slug.Any(c => !(char.IsLetterOrDigit(c) || c is '-' or '_' or '/')))
            throw new ArgumentException("آدرس صفحه معتبر نیست.", nameof(value));
        return new(slug);
    }
    public override string ToString() => Value;
}

public sealed class ContentPage : AggregateRoot<ContentPageId>
{
    private ContentPage(ContentPageId id, string title, ContentSlug slug, ContentKind kind, string body, string? summary, string? coverImageUrl, string? seoTitle, string? seoDescription, PagePlacement placement, Guid? productId, bool featured, int sortOrder) : base(id)
    {
        ValidatePlacement(placement, productId);
        Title = ValidateTitle(title); Slug = slug; Kind = kind; Body = ValidateBody(body); Summary = Normalize(summary, 500); CoverImageUrl = Normalize(coverImageUrl, 1000); SeoTitle = Normalize(seoTitle, 160); SeoDescription = Normalize(seoDescription, 320); Placement = placement; ProductId = placement == PagePlacement.Product ? productId : null; IsFeatured = featured; SortOrder = sortOrder; Status = PublicationStatus.Draft; CreatedAt = UpdatedAt = DateTimeOffset.UtcNow;
    }
    private ContentPage() : base(default) { Title = string.Empty; Slug = null!; Body = string.Empty; }
    public string Title { get; private set; } public ContentSlug Slug { get; private set; } public ContentKind Kind { get; private set; } public string Body { get; private set; }
    public string? Summary { get; private set; } public string? CoverImageUrl { get; private set; } public string? SeoTitle { get; private set; } public string? SeoDescription { get; private set; }
    public PagePlacement Placement { get; private set; } public Guid? ProductId { get; private set; } public bool IsFeatured { get; private set; } public int SortOrder { get; private set; }
    public PublicationStatus Status { get; private set; } public DateTimeOffset? PublishedAt { get; private set; } public DateTimeOffset CreatedAt { get; private set; } public DateTimeOffset UpdatedAt { get; private set; }
    public static ContentPage Create(string title, string slug, ContentKind kind, string body, string? summary = null, string? coverImageUrl = null, string? seoTitle = null, string? seoDescription = null, PagePlacement placement = PagePlacement.General, Guid? productId = null, bool featured = false, int sortOrder = 0) => new(ContentPageId.New(), title, ContentSlug.Create(slug), kind, body, summary, coverImageUrl, seoTitle, seoDescription, placement, productId, featured, sortOrder);
    public void Update(string title, string slug, ContentKind kind, string body, string? summary, string? coverImageUrl, string? seoTitle, string? seoDescription, PagePlacement placement = PagePlacement.General, Guid? productId = null, bool featured = false, int sortOrder = 0)
    { ValidatePlacement(placement, productId); Title = ValidateTitle(title); Slug = ContentSlug.Create(slug); Kind = kind; Body = ValidateBody(body); Summary = Normalize(summary, 500); CoverImageUrl = Normalize(coverImageUrl, 1000); SeoTitle = Normalize(seoTitle, 160); SeoDescription = Normalize(seoDescription, 320); Placement = placement; ProductId = placement == PagePlacement.Product ? productId : null; IsFeatured = featured; SortOrder = sortOrder; Touch(); }
    public void Publish() { if (string.IsNullOrWhiteSpace(Body)) throw new InvalidOperationException("صفحه بدون محتوا قابل انتشار نیست."); Status = PublicationStatus.Published; PublishedAt ??= DateTimeOffset.UtcNow; Touch(); }
    public void Unpublish() { Status = PublicationStatus.Draft; Touch(); } public void Archive() { Status = PublicationStatus.Archived; Touch(); }
    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
    private static void ValidatePlacement(PagePlacement placement, Guid? productId)
    { if (placement == PagePlacement.Product && productId is null) throw new InvalidOperationException("محتوای صفحهٔ محصول باید به محصول متصل باشد."); if (placement != PagePlacement.Product && productId is not null) throw new InvalidOperationException("شناسهٔ محصول فقط برای placement محصول مجاز است."); }
    private static string ValidateTitle(string value) { var result = Guard.NotEmpty(value, nameof(value)).Trim(); return result.Length <= 200 ? result : throw new ArgumentOutOfRangeException(nameof(value)); }
    private static string ValidateBody(string value) { var result = Guard.NotEmpty(value, nameof(value)); return result.Length <= 1_000_000 ? result : throw new ArgumentOutOfRangeException(nameof(value)); }
    private static string? Normalize(string? value, int max) { if (string.IsNullOrWhiteSpace(value)) return null; var result = value.Trim(); return result.Length <= max ? result : throw new ArgumentOutOfRangeException(nameof(value)); }
}
