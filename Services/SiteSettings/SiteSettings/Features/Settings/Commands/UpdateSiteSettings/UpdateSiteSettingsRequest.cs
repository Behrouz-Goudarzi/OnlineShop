namespace OnlineShop.Services.SiteSettings.Features.Settings.Commands.UpdateSiteSettings;

public sealed record UpdateSiteSettingsRequest(
    string SiteName,
    string SiteDescription,
    string? LogoUrl,
    string? FaviconUrl,
    string? DefaultTitle,
    string? DefaultMetaDescription,
    string? DefaultKeywords,
    string? CanonicalBaseUrl,
    string? OpenGraphImageUrl,
    string? TwitterHandle,
    string? InstagramUrl,
    string? TelegramUrl,
    string? SupportPhone,
    string? SupportEmail,
    string? Address,
    string? HeadScripts,
    string? BodyStartScripts,
    string? BodyEndScripts,
    bool MaintenanceMode,
    string? MaintenanceMessage);
