using System.Linq.Expressions;
using OnlineShop.Services.SiteSettings.Domain;

namespace OnlineShop.Services.SiteSettings.Features.Settings.Queries.GetPublicSettings;

public sealed record PublicSiteSettingsResponse(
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
    bool MaintenanceMode,
    string? MaintenanceMessage,
    string? ContactPageTitle,
    string? ContactPageContent,
    string? RulesPageTitle,
    string? RulesPageContent)
{
    internal static readonly Expression<Func<SiteSetting, PublicSiteSettingsResponse>> Selector = x => new PublicSiteSettingsResponse(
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
        x.MaintenanceMode,
        x.MaintenanceMessage,
        x.ContactPageTitle,
        x.ContactPageContent,
        x.RulesPageTitle,
        x.RulesPageContent);
}
