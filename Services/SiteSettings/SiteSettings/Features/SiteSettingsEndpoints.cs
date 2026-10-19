using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using OnlineShop.Services.SiteSettings.Domain;
using OnlineShop.Services.SiteSettings.Persistence;
using System.Security.Claims;
namespace OnlineShop.Services.SiteSettings.Features;
public static class SiteSettingsEndpoints
{
    public static IEndpointRouteBuilder MapSiteSettingsApi(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("api/site-settings", async (SiteSettingsDbContext db, CancellationToken ct) => Results.Ok(await db.Settings.AsNoTracking().Select(x => new PublicSiteSettings(x.SiteName, x.SiteDescription, x.LogoUrl, x.FaviconUrl, x.DefaultTitle, x.DefaultMetaDescription, x.DefaultKeywords, x.CanonicalBaseUrl, x.OpenGraphImageUrl, x.TwitterHandle, x.InstagramUrl, x.TelegramUrl, x.SupportPhone, x.SupportEmail, x.Address, x.MaintenanceMode, x.MaintenanceMessage)).SingleAsync(ct))).AllowAnonymous();
        var admin = endpoints.MapGroup("api/admin/site-settings").RequireAuthorization("BackOffice");
        admin.MapGet("", async (SiteSettingsDbContext db, CancellationToken ct) => Results.Ok(await db.Settings.AsNoTracking().SingleAsync(ct)));
        admin.MapPut("", async (SiteSettingRequest request, SiteSettingsDbContext db, ClaimsPrincipal principal, CancellationToken ct) => { var setting = await db.Settings.SingleAsync(ct); Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId); setting.Update(request.SiteName, request.SiteDescription, request.LogoUrl, request.FaviconUrl, request.DefaultTitle, request.DefaultMetaDescription, request.DefaultKeywords, request.CanonicalBaseUrl, request.OpenGraphImageUrl, request.TwitterHandle, request.InstagramUrl, request.TelegramUrl, request.SupportPhone, request.SupportEmail, request.Address, request.HeadScripts, request.BodyStartScripts, request.BodyEndScripts, request.MaintenanceMode, request.MaintenanceMessage, actorId == Guid.Empty ? null : actorId); await db.SaveChangesAsync(ct); return Results.Ok(setting); }).RequireAuthorization("AdminOnly");
        return endpoints;
    }
    public sealed record SiteSettingRequest(string SiteName, string SiteDescription, string? LogoUrl, string? FaviconUrl, string? DefaultTitle, string? DefaultMetaDescription, string? DefaultKeywords, string? CanonicalBaseUrl, string? OpenGraphImageUrl, string? TwitterHandle, string? InstagramUrl, string? TelegramUrl, string? SupportPhone, string? SupportEmail, string? Address, string? HeadScripts, string? BodyStartScripts, string? BodyEndScripts, bool MaintenanceMode, string? MaintenanceMessage);
    public sealed record PublicSiteSettings(string SiteName, string SiteDescription, string? LogoUrl, string? FaviconUrl, string? DefaultTitle, string? DefaultMetaDescription, string? DefaultKeywords, string? CanonicalBaseUrl, string? OpenGraphImageUrl, string? TwitterHandle, string? InstagramUrl, string? TelegramUrl, string? SupportPhone, string? SupportEmail, string? Address, bool MaintenanceMode, string? MaintenanceMessage);
}
