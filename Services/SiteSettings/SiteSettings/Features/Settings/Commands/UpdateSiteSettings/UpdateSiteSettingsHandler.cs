using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.SiteSettings.Domain;
using OnlineShop.Services.SiteSettings.Features.Settings.Queries.GetAdminSettings;
using OnlineShop.Services.SiteSettings.Persistence;

namespace OnlineShop.Services.SiteSettings.Features.Settings.Commands.UpdateSiteSettings;

internal static class UpdateSiteSettingsHandler
{
    internal static async Task<IResult> HandleAsync(UpdateSiteSettingsRequest request, ISiteSettingsDbContext db,
        ClaimsPrincipal principal, CancellationToken ct)
    {
        var setting = await db.Set<SiteSetting>().SingleAsync(ct);
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId);

        setting.UpdateIdentity(request.SiteName, request.SiteDescription, request.LogoUrl, request.FaviconUrl);
        setting.UpdateSeo(request.DefaultTitle, request.DefaultMetaDescription, request.DefaultKeywords,
            request.CanonicalBaseUrl, request.OpenGraphImageUrl, request.TwitterHandle);
        setting.UpdateContact(request.SupportPhone, request.SupportEmail, request.Address, request.InstagramUrl,
            request.TelegramUrl);
        setting.UpdateStorefrontPages(request.AboutTitle, request.AboutSubtitle, request.AboutHeroImageUrl,
            request.AboutBody, request.AboutHighlights, request.ContactPageTitle, request.ContactPageContent,
            request.RulesPageTitle, request.RulesPageContent);
        setting.UpdateStorefrontHero(request.HeroEyebrow, request.HeroTitle, request.HeroSubtitle, request.HeroImageUrl);
        setting.UpdateTrustBadge(request.TrustBadgeEnabled, request.TrustBadgeScriptUrl);
        setting.UpdateScripts(request.HeadScripts, request.BodyStartScripts, request.BodyEndScripts,
            actorId == Guid.Empty ? null : actorId);
        setting.SetMaintenanceMode(request.MaintenanceMode, request.MaintenanceMessage);

        await db.SaveChangesAsync(ct);
        return Results.Ok(AdminSiteSettingsResponse.From(setting));
    }
}
