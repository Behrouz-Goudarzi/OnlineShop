using OnlineShop.Shared.Kernel;
using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Content.Domain;

public enum StorySlideKind { Image = 1, Video = 2 }

public readonly record struct StoryId(Guid Value) : IStronglyTypedId<Guid>
{
    public static StoryId New() => new(Guid.NewGuid());
    public static StoryId Parse(string value) => Guid.TryParse(value, out var id) ? new(id) : throw new FormatException("شناسهٔ استوری معتبر نیست.");
    public static explicit operator Guid(StoryId id) => id.Value;
}

/// <summary>One frame of a story: a still image or a short clip with its own caption.</summary>
public sealed class StorySlide
{
    private StorySlide() { MediaUrl = string.Empty; }
    private StorySlide(Guid id, StorySlideKind kind, string mediaUrl, string? caption, int durationSeconds, int sortOrder)
    {
        Id = id; Kind = kind; MediaUrl = mediaUrl; Caption = caption; DurationSeconds = durationSeconds; SortOrder = sortOrder;
    }

    public Guid Id { get; private set; }
    public StoryId StoryId { get; private set; }
    public StorySlideKind Kind { get; private set; }
    public string MediaUrl { get; private set; }
    public string? Caption { get; private set; }
    /// <summary>Seconds a still image stays on screen; a video plays to its own end.</summary>
    public int DurationSeconds { get; private set; }
    public int SortOrder { get; private set; }

    internal static StorySlide Create(StorySlideKind kind, string mediaUrl, string? caption, int durationSeconds, int sortOrder)
        => new(Guid.NewGuid(), kind, mediaUrl, caption, durationSeconds, sortOrder);
}

/// <summary>A product that the story recommends; together they form the package sold at the end.</summary>
public sealed class StoryProduct
{
    private StoryProduct() { }
    private StoryProduct(Guid productId, int sortOrder) => (ProductId, SortOrder) = (productId, sortOrder);

    public StoryId StoryId { get; private set; }
    public Guid ProductId { get; private set; }
    public int SortOrder { get; private set; }

    internal static StoryProduct Create(Guid productId, int sortOrder) => new(productId, sortOrder);
}

public sealed record StorySlideDraft(StorySlideKind Kind, string MediaUrl, string? Caption, int DurationSeconds);

/// <summary>
/// A swipeable recipe story: ordered frames that walk the shopper through a dish and end on the
/// package of ingredients the story recommends.
/// </summary>
public sealed class Story : AggregateRoot<StoryId>
{
    private const int MaxSlides = 30;
    private const int MaxProducts = 20;
    private readonly List<StorySlide> _slides = [];
    private readonly List<StoryProduct> _products = [];

    private Story(StoryId id, string title, ContentSlug slug, string? summary, string? coverImageUrl, string? musicUrl, int sortOrder) : base(id)
    {
        Title = ValidateTitle(title);
        Slug = slug;
        Summary = Normalize(summary, 500);
        CoverImageUrl = Normalize(coverImageUrl, 1000);
        MusicUrl = Normalize(musicUrl, 1000);
        SortOrder = sortOrder;
        Status = PublicationStatus.Draft;
        CreatedAt = UpdatedAt = DateTimeOffset.UtcNow;
    }

    private Story() : base(default) { Title = string.Empty; Slug = null!; }

    public string Title { get; private set; }
    public ContentSlug Slug { get; private set; }
    public string? Summary { get; private set; }
    public string? CoverImageUrl { get; private set; }
    /// <summary>Optional background track that plays under the frames in the full-screen viewer.</summary>
    public string? MusicUrl { get; private set; }
    public PublicationStatus Status { get; private set; }
    public int SortOrder { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public IReadOnlyCollection<StorySlide> Slides => _slides.AsReadOnly();
    public IReadOnlyCollection<StoryProduct> Products => _products.AsReadOnly();

    public static Story Create(string title, string slug, string? summary, string? coverImageUrl, string? musicUrl = null, int sortOrder = 0)
        => new(StoryId.New(), title, ContentSlug.Create(slug), summary, coverImageUrl, musicUrl, sortOrder);

    public void Update(string title, string slug, string? summary, string? coverImageUrl, string? musicUrl, int sortOrder)
    {
        Title = ValidateTitle(title);
        Slug = ContentSlug.Create(slug);
        Summary = Normalize(summary, 500);
        CoverImageUrl = Normalize(coverImageUrl, 1000);
        MusicUrl = Normalize(musicUrl, 1000);
        SortOrder = sortOrder;
        Touch();
    }

    public void ReplaceSlides(IEnumerable<StorySlideDraft> slides)
    {
        var drafts = slides.ToArray();
        if (drafts.Length > MaxSlides) throw new InvalidOperationException($"یک استوری حداکثر {MaxSlides} فریم می‌پذیرد.");
        var ordered = drafts.Select((draft, index) => StorySlide.Create(
            draft.Kind,
            ValidateMedia(draft.MediaUrl),
            Normalize(draft.Caption, 300),
            Math.Clamp(draft.DurationSeconds <= 0 ? 5 : draft.DurationSeconds, 2, 30),
            index)).ToArray();
        _slides.Clear();
        _slides.AddRange(ordered);
        Touch();
    }

    public void ReplaceProducts(IEnumerable<Guid> productIds)
    {
        var ids = productIds.Where(id => id != Guid.Empty).Distinct().ToArray();
        if (ids.Length > MaxProducts) throw new InvalidOperationException($"یک استوری حداکثر {MaxProducts} محصول پیشنهاد می‌دهد.");
        _products.Clear();
        _products.AddRange(ids.Select((id, index) => StoryProduct.Create(id, index)));
        Touch();
    }

    public void Publish()
    {
        if (_slides.Count == 0) throw new InvalidOperationException("استوری بدون فریم قابل انتشار نیست.");
        if (_products.Count == 0) throw new InvalidOperationException("استوری باید حداقل یک محصول برای خرید پیشنهاد دهد.");
        Status = PublicationStatus.Published;
        PublishedAt ??= DateTimeOffset.UtcNow;
        Touch();
    }

    public void Archive() { Status = PublicationStatus.Archived; Touch(); }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
    private static string ValidateTitle(string value) { var result = Guard.NotEmpty(value, nameof(value)).Trim(); return result.Length <= 200 ? result : throw new ArgumentOutOfRangeException(nameof(value)); }
    private static string ValidateMedia(string value) { var result = Guard.NotEmpty(value, nameof(value)).Trim(); return result.Length <= 1000 ? result : throw new ArgumentOutOfRangeException(nameof(value)); }
    private static string? Normalize(string? value, int max) { if (string.IsNullOrWhiteSpace(value)) return null; var result = value.Trim(); return result.Length <= max ? result : throw new ArgumentOutOfRangeException(nameof(value)); }
}
