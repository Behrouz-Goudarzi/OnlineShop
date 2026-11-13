using System.Linq.Expressions;
using OnlineShop.Services.SiteSettings.Domain;

namespace OnlineShop.Services.SiteSettings.Features.Settings.Queries.GetAdminSettings;

public sealed record AdminSiteSettingsResponse(
    Guid Id,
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
    string? MaintenanceMessage)
{
    internal static readonly Expression<Func<SiteSetting, AdminSiteSettingsResponse>> Selector = x => new AdminSiteSettingsResponse(
        x.Id.Value,
        x.SiteName,
        x.SiteDescription,
        x.LogoUrl,
        x.FaviconUrl,
        x.DefaultTitle,
        x.DefaultMetaDescription,
        x.DefaultKeywords,
        x.CanonicalBaseUrl,
        x.OpenGraphImageUrl,
        x.TwitterHandle,
        x.InstagramUrl,
        x.TelegramUrl,
        x.SupportPhone,
        x.SupportEmail,
        x.Address,
        x.HeadScripts,
        x.BodyStartScripts,
        x.BodyEndScripts,
        x.MaintenanceMode,
        x.MaintenanceMessage);

    internal static AdminSiteSettingsResponse From(SiteSetting setting) => new(
        setting.Id.Value,
        setting.SiteName,
        setting.SiteDescription,
        setting.LogoUrl,
        setting.FaviconUrl,
        setting.DefaultTitle,
        setting.DefaultMetaDescription,
        setting.DefaultKeywords,
        setting.CanonicalBaseUrl,
        setting.OpenGraphImageUrl,
        setting.TwitterHandle,
        setting.InstagramUrl,
        setting.TelegramUrl,
        setting.SupportPhone,
        setting.SupportEmail,
        setting.Address,
        setting.HeadScripts,
        setting.BodyStartScripts,
        setting.BodyEndScripts,
        setting.MaintenanceMode,
        setting.MaintenanceMessage);
}
