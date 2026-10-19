using System.Net.Http.Json;
namespace WebApp.Infrastructure;
public sealed class SiteSettingsApiClient(HttpClient http) { public Task<PublicSiteSettings?> GetAsync(CancellationToken ct = default) => http.GetFromJsonAsync<PublicSiteSettings>("api/site-settings", ct); }
public sealed record PublicSiteSettings(string SiteName, string SiteDescription, string? LogoUrl, string? FaviconUrl, string? DefaultTitle, string? DefaultMetaDescription, string? DefaultKeywords, string? CanonicalBaseUrl, string? OpenGraphImageUrl, string? TwitterHandle, string? InstagramUrl, string? TelegramUrl, string? SupportPhone, string? SupportEmail, string? Address, bool MaintenanceMode, string? MaintenanceMessage);
