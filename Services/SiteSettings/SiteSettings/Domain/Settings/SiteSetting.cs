using OnlineShop.Services.SiteSettings.Domain.Settings.StronglyTypeds;
using OnlineShop.Shared.Kernel;
using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.SiteSettings.Domain;

public sealed class SiteSetting : AggregateRoot<SiteSettingId>
{
    internal SiteSetting() : base(SiteSettingId.Singleton) { }

    public string SiteName { get; private set; } = "فروشگاه حبوتئین";
    public string SiteDescription { get; private set; } = "فروشگاه آنلاین شما";
    public string? LogoUrl { get; private set; }
    public string? FaviconUrl { get; private set; }
    public string? DefaultTitle { get; private set; } = "فروشگاه حبوتئین";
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
    public string? ContactPageTitle { get; private set; } = "تماس با ما";
    public string? ContactPageContent { get; private set; } = "<p>این متن جایگزین است و باید از طریق تنظیمات سایت ویرایش شود.</p>\n<p>برای ارتباط با پشتیبانی از راه‌های ارتباطی اعلام‌شده در همین صفحه استفاده کنید.</p>";
    public string? RulesPageTitle { get; private set; } = "قوانین و مقررات";
    public string? RulesPageContent { get; private set; } = "<p>این متن جایگزین است و باید از طریق تنظیمات سایت ویرایش شود.</p>\n<ul>\n<li>شرایط ثبت سفارش و پرداخت در این بخش نوشته می‌شود.</li>\n<li>شرایط ارسال و بازگشت کالا در این بخش نوشته می‌شود.</li>\n</ul>";
    public string? AboutTitle { get; private set; } = "دربارهٔ ما";
    public string? AboutSubtitle { get; private set; }
    public string? AboutHeroImageUrl { get; private set; }
    public string? AboutBody { get; private set; }
    public string? AboutHighlights { get; private set; }
    public string? HeroEyebrow { get; private set; }
    public string? HeroTitle { get; private set; }
    public string? HeroSubtitle { get; private set; }
    public string? HeroImageUrl { get; private set; }
    public bool TrustBadgeEnabled { get; private set; }
    public string? TrustBadgeScriptUrl { get; private set; }
    public string? HeadScripts { get; private set; }
    public string? BodyStartScripts { get; private set; }
    public string? BodyEndScripts { get; private set; }
    public bool MaintenanceMode { get; private set; }
    public string? MaintenanceMessage { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; } = DateTimeOffset.UnixEpoch;
    public DateTimeOffset? ScriptsUpdatedAt { get; private set; }
    public Guid? ScriptsUpdatedByUserId { get; private set; }

    public void UpdateIdentity(string siteName, string siteDescription, string? logoUrl, string? faviconUrl)
    {
        var name = Guard.NotEmpty(siteName, nameof(siteName));
        if (name.Length > 120) throw new ArgumentException("طول اطلاعات سایت معتبر نیست.", nameof(siteName));
        if (siteDescription is null) throw new ArgumentException("طول اطلاعات سایت معتبر نیست.", nameof(siteDescription));
        var description = siteDescription.Trim();
        if (description.Length > 500) throw new ArgumentException("طول اطلاعات سایت معتبر نیست.", nameof(siteDescription));
        SiteName = name;
        SiteDescription = description;
        LogoUrl = Clean(logoUrl);
        FaviconUrl = Clean(faviconUrl);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateSeo(string? defaultTitle, string? defaultMetaDescription, string? defaultKeywords,
        string? canonicalBaseUrl, string? openGraphImageUrl, string? twitterHandle)
    {
        DefaultTitle = Clean(defaultTitle);
        DefaultMetaDescription = Clean(defaultMetaDescription);
        DefaultKeywords = Clean(defaultKeywords);
        CanonicalBaseUrl = Clean(canonicalBaseUrl);
        OpenGraphImageUrl = Clean(openGraphImageUrl);
        TwitterHandle = Clean(twitterHandle);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateContact(string? supportPhone, string? supportEmail, string? address, string? instagramUrl,
        string? telegramUrl)
    {
        SupportPhone = Clean(supportPhone);
        SupportEmail = Clean(supportEmail);
        Address = Clean(address);
        InstagramUrl = Clean(instagramUrl);
        TelegramUrl = Clean(telegramUrl);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// The about landing page and the two legal pages are storefront content, so they are
    /// edited from the same settings screen that already owns the contact details.
    /// </summary>
    public void UpdateStorefrontPages(string? aboutTitle, string? aboutSubtitle, string? aboutHeroImageUrl,
        string? aboutBody, string? aboutHighlights, string? contactPageTitle, string? contactPageContent,
        string? rulesPageTitle, string? rulesPageContent)
    {
        AboutTitle = Limit(aboutTitle, 200, nameof(aboutTitle));
        AboutSubtitle = Limit(aboutSubtitle, 500, nameof(aboutSubtitle));
        AboutHeroImageUrl = Limit(aboutHeroImageUrl, 2000, nameof(aboutHeroImageUrl));
        AboutBody = Limit(aboutBody, 20000, nameof(aboutBody));
        AboutHighlights = Limit(aboutHighlights, 4000, nameof(aboutHighlights));
        ContactPageTitle = Limit(contactPageTitle, 200, nameof(contactPageTitle));
        ContactPageContent = Limit(contactPageContent, 20000, nameof(contactPageContent));
        RulesPageTitle = Limit(rulesPageTitle, 200, nameof(rulesPageTitle));
        RulesPageContent = Limit(rulesPageContent, 20000, nameof(rulesPageContent));
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateStorefrontHero(string? eyebrow, string? title, string? subtitle, string? imageUrl)
    {
        HeroEyebrow = Limit(eyebrow, 200, nameof(eyebrow));
        HeroTitle = Limit(title, 200, nameof(title));
        HeroSubtitle = Limit(subtitle, 500, nameof(subtitle));
        HeroImageUrl = Limit(imageUrl, 2000, nameof(imageUrl));
        if (HeroImageUrl is not null && !IsAbsoluteHttpUrl(HeroImageUrl))
            throw new ArgumentException("نشانی تصویر باید یک آدرس کامل http یا https باشد.", nameof(imageUrl));
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateTrustBadge(bool enabled, string? scriptUrl)
    {
        var cleanUrl = Limit(scriptUrl, 2000, nameof(scriptUrl));
        if (cleanUrl is not null && !IsAbsoluteHttpsUrl(cleanUrl))
            throw new ArgumentException("نشانی اسکریپت نماد اعتماد باید یک آدرس کامل https باشد.", nameof(scriptUrl));
        if (enabled && cleanUrl is null)
            throw new ArgumentException("برای فعال‌کردن نماد اعتماد، نشانی اسکریپت https الزامی است.", nameof(scriptUrl));

        TrustBadgeEnabled = enabled;
        TrustBadgeScriptUrl = cleanUrl;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateScripts(string? headScripts, string? bodyStartScripts, string? bodyEndScripts, Guid? actorId = null)
    {
        var head = Clean(headScripts);
        var bodyStart = Clean(bodyStartScripts);
        var bodyEnd = Clean(bodyEndScripts);
        var scriptsChanged = HeadScripts != head || BodyStartScripts != bodyStart || BodyEndScripts != bodyEnd;
        HeadScripts = head;
        BodyStartScripts = bodyStart;
        BodyEndScripts = bodyEnd;
        UpdatedAt = DateTimeOffset.UtcNow;
        if (scriptsChanged)
        {
            ScriptsUpdatedAt = UpdatedAt;
            ScriptsUpdatedByUserId = actorId;
        }
    }

    public void SetMaintenanceMode(bool enabled, string? message)
    {
        MaintenanceMode = enabled;
        MaintenanceMessage = Clean(message);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsAbsoluteHttpUrl(string value) => Uri.TryCreate(value, UriKind.Absolute, out var uri) && !string.IsNullOrWhiteSpace(uri.Host) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    private static bool IsAbsoluteHttpsUrl(string value) => Uri.TryCreate(value, UriKind.Absolute, out var uri) && !string.IsNullOrWhiteSpace(uri.Host) &&
        uri.Scheme == Uri.UriSchemeHttps;

    private static string? Limit(string? value, int max, string name)
    {
        var clean = Clean(value);
        if (clean is null) return null;
        return clean.Length <= max ? clean : throw new ArgumentException("طول اطلاعات سایت معتبر نیست.", name);
    }
}
