namespace OnlineShop.Services.Advertising.Domain;

public enum Placement { Home = 1, Product = 2, ContentPage = 3 }
public enum CampaignStatus { Draft = 1, Active = 2, Paused = 3, Archived = 4 }

public sealed class Campaign
{
    private Campaign() { Name = Title = TargetUrl = string.Empty; }

    private Campaign(Guid id, string name, string title, string? description, string? imageUrl, string targetUrl,
        Placement placement, Guid? productId, Guid? contentPageId, DateTimeOffset startAt, DateTimeOffset endAt,
        int priority, int maxImpressions, int maxClicks)
    {
        Id = id; Update(name, title, description, imageUrl, targetUrl, placement, productId, contentPageId,
            startAt, endAt, priority, maxImpressions, maxClicks);
        Status = CampaignStatus.Draft; CreatedAt = UpdatedAt = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public string? ImageUrl { get; private set; }
    public string TargetUrl { get; private set; } = string.Empty;
    public Placement Placement { get; private set; }
    public Guid? ProductId { get; private set; }
    public Guid? ContentPageId { get; private set; }
    public DateTimeOffset StartAt { get; private set; }
    public DateTimeOffset EndAt { get; private set; }
    public int Priority { get; private set; }
    public int MaxImpressions { get; private set; }
    public int MaxClicks { get; private set; }
    public int Impressions { get; private set; }
    public int Clicks { get; private set; }
    public CampaignStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static Campaign Create(string name, string title, string? description, string? imageUrl, string targetUrl,
        Placement placement, Guid? productId, Guid? contentPageId, DateTimeOffset startAt, DateTimeOffset endAt,
        int priority, int maxImpressions, int maxClicks) => new(Guid.NewGuid(), name, title, description, imageUrl,
        targetUrl, placement, productId, contentPageId, startAt, endAt, priority, maxImpressions, maxClicks);

    public void Update(string name, string title, string? description, string? imageUrl, string targetUrl,
        Placement placement, Guid? productId, Guid? contentPageId, DateTimeOffset startAt, DateTimeOffset endAt,
        int priority, int maxImpressions, int maxClicks)
    {
        Validate(name, title, targetUrl, placement, productId, contentPageId, startAt, endAt, priority, maxImpressions, maxClicks);
        Name = name.Trim(); Title = title.Trim(); Description = Normalize(description, 2000); ImageUrl = Normalize(imageUrl, 1000);
        TargetUrl = targetUrl.Trim(); Placement = placement; ProductId = productId; ContentPageId = contentPageId;
        StartAt = startAt; EndAt = endAt; Priority = priority; MaxImpressions = maxImpressions; MaxClicks = maxClicks;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Activate()
    {
        if (Status == CampaignStatus.Archived) throw new InvalidOperationException("کمپین آرشیوشده قابل فعال‌سازی نیست.");
        if (EndAt <= DateTimeOffset.UtcNow) throw new InvalidOperationException("کمپین منقضی‌شده قابل فعال‌سازی نیست.");
        Status = CampaignStatus.Active; UpdatedAt = DateTimeOffset.UtcNow;
    }
    public void Pause() { if (Status == CampaignStatus.Archived) throw new InvalidOperationException("کمپین آرشیوشده قابل توقف نیست."); Status = CampaignStatus.Paused; UpdatedAt = DateTimeOffset.UtcNow; }
    public void Archive() { Status = CampaignStatus.Archived; UpdatedAt = DateTimeOffset.UtcNow; }
    public void RecordImpression() { if (MaxImpressions == 0 || Impressions < MaxImpressions) Impressions++; }
    public void RecordClick() { if (MaxClicks == 0 || Clicks < MaxClicks) Clicks++; }

    private static void Validate(string name, string title, string targetUrl, Placement placement, Guid? productId, Guid? contentPageId,
        DateTimeOffset startAt, DateTimeOffset endAt, int priority, int maxImpressions, int maxClicks)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length is < 2 or > 120) throw new ArgumentException("نام کمپین باید بین ۲ تا ۱۲۰ کاراکتر باشد.");
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length is < 2 or > 200) throw new ArgumentException("عنوان کمپین باید بین ۲ تا ۲۰۰ کاراکتر باشد.");
        if (!Uri.TryCreate(targetUrl, UriKind.Absolute, out var target) || target.Scheme is not ("http" or "https")) throw new ArgumentException("TargetUrl باید یک URL معتبر باشد.");
        if (endAt <= startAt) throw new ArgumentException("تاریخ پایان باید بعد از تاریخ شروع باشد.");
        if (priority < 0 || maxImpressions < 0 || maxClicks < 0) throw new ArgumentOutOfRangeException(nameof(priority));
        if (placement == Placement.Product && (productId is null || contentPageId is not null) || placement == Placement.ContentPage && (contentPageId is null || productId is not null) || placement == Placement.Home && (productId is not null || contentPageId is not null))
            throw new InvalidOperationException("شناسهٔ هدف باید با placement کمپین مطابقت داشته باشد.");
    }
    private static string? Normalize(string? value, int max) => string.IsNullOrWhiteSpace(value) ? null : value.Trim().Length <= max ? value.Trim() : throw new ArgumentOutOfRangeException(nameof(value));
}
