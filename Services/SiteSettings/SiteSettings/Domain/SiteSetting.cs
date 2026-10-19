namespace OnlineShop.Services.SiteSettings.Domain;

public sealed class SiteSetting
{
    public static readonly Guid SingletonId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    public Guid Id { get; private set; } = SingletonId;
    public string SiteName { get; private set; } = "نوا استور";
    public string SiteDescription { get; private set; } = "فروشگاه آنلاین شما";
    public string? LogoUrl { get; private set; }
    public string? FaviconUrl { get; private set; }
    public string? DefaultTitle { get; private set; } = "نوا استور";
    public string? DefaultMetaDescription { get; private set; }
    public string? DefaultKeywords { get; private set; }
    public string? CanonicalBaseUrl { get; private set; }
    public string? OpenGraphImageUrl { get; private set; }
    public string? TwitterHandle { get; private set; }
    public string? InstagramUrl { get; private set; }
    public string? TelegramUrl { get; private set; }
    public string? SupportPhone { get; private set; }
    public string? SupportEmail { get; private set; }
    public string? Address { get; private set; }
    public string? HeadScripts { get; private set; }
    public string? BodyStartScripts { get; private set; }
    public string? BodyEndScripts { get; private set; }
    public bool MaintenanceMode { get; private set; }
    public string? MaintenanceMessage { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; } = DateTimeOffset.UnixEpoch;
    public DateTimeOffset? ScriptsUpdatedAt { get; private set; }
    public Guid? ScriptsUpdatedByUserId { get; private set; }

    public void Update(string siteName, string siteDescription, string? logoUrl, string? faviconUrl,
        string? defaultTitle, string? defaultMetaDescription, string? defaultKeywords, string? canonicalBaseUrl,
        string? openGraphImageUrl, string? twitterHandle, string? instagramUrl, string? telegramUrl,
        string? supportPhone, string? supportEmail, string? address, string? headScripts, string? bodyStartScripts,
        string? bodyEndScripts, bool maintenanceMode, string? maintenanceMessage, Guid? actorId = null)
    {
        if (string.IsNullOrWhiteSpace(siteName)) throw new ArgumentException("نام سایت الزامی است.", nameof(siteName));
        if (siteName.Length > 120 || siteDescription.Length > 500) throw new ArgumentException("طول اطلاعات سایت معتبر نیست.");
        SiteName = siteName.Trim(); SiteDescription = siteDescription.Trim(); LogoUrl = Clean(logoUrl); FaviconUrl = Clean(faviconUrl);
        DefaultTitle = Clean(defaultTitle); DefaultMetaDescription = Clean(defaultMetaDescription); DefaultKeywords = Clean(defaultKeywords);
        CanonicalBaseUrl = Clean(canonicalBaseUrl); OpenGraphImageUrl = Clean(openGraphImageUrl); TwitterHandle = Clean(twitterHandle);
        InstagramUrl = Clean(instagramUrl); TelegramUrl = Clean(telegramUrl); SupportPhone = Clean(supportPhone); SupportEmail = Clean(supportEmail); Address = Clean(address);
        var scriptsChanged = HeadScripts != Clean(headScripts) || BodyStartScripts != Clean(bodyStartScripts) || BodyEndScripts != Clean(bodyEndScripts);
        HeadScripts = Clean(headScripts); BodyStartScripts = Clean(bodyStartScripts); BodyEndScripts = Clean(bodyEndScripts);
        MaintenanceMode = maintenanceMode; MaintenanceMessage = Clean(maintenanceMessage); UpdatedAt = DateTimeOffset.UtcNow;
        if (scriptsChanged) { ScriptsUpdatedAt = UpdatedAt; ScriptsUpdatedByUserId = actorId; }
    }
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
