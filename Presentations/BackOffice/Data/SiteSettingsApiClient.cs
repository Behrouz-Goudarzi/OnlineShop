using System.Net.Http.Json;
namespace BackOffice.Data;
public sealed class SiteSettingsApiClient(HttpClient http)
{
    public Task<SiteSettingsModel?> GetAsync(CancellationToken ct = default) => http.GetFromJsonAsync<SiteSettingsModel>("api/admin/site-settings", ct);
    public async Task<SiteSettingsModel> SaveAsync(SiteSettingsModel model, CancellationToken ct = default) { using var response = await http.PutAsJsonAsync("api/admin/site-settings", model, ct); response.EnsureSuccessStatusCode(); return (await response.Content.ReadFromJsonAsync<SiteSettingsModel>(cancellationToken: ct))!; }
}
public sealed class SiteSettingsModel
{
    public Guid Id { get; set; } public string SiteName { get; set; } = ""; public string SiteDescription { get; set; } = ""; public string? LogoUrl { get; set; } public string? FaviconUrl { get; set; }
    public string? DefaultTitle { get; set; } public string? DefaultMetaDescription { get; set; } public string? DefaultKeywords { get; set; } public string? CanonicalBaseUrl { get; set; } public string? OpenGraphImageUrl { get; set; } public string? TwitterHandle { get; set; }
    public string? InstagramUrl { get; set; } public string? TelegramUrl { get; set; } public string? SupportPhone { get; set; } public string? SupportEmail { get; set; } public string? Address { get; set; }
    public string? HeadScripts { get; set; } public string? BodyStartScripts { get; set; } public string? BodyEndScripts { get; set; } public bool MaintenanceMode { get; set; } public string? MaintenanceMessage { get; set; }
    public string? AboutTitle { get; set; } public string? AboutSubtitle { get; set; } public string? AboutHeroImageUrl { get; set; } public string? AboutBody { get; set; } public string? AboutHighlights { get; set; }
    public string? ContactPageTitle { get; set; } public string? ContactPageContent { get; set; } public string? RulesPageTitle { get; set; } public string? RulesPageContent { get; set; }
}
