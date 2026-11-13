using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.SiteSettings.Domain;
using OnlineShop.Services.SiteSettings.Persistence;

namespace OnlineShop.Services.SiteSettings.Features.Settings.Queries.GetPublicSettings;

internal static class GetPublicSettingsHandler
{
    internal static async Task<IResult> HandleAsync(ISiteSettingsDbContext db, CancellationToken ct) =>
        Results.Ok(await db.Query<SiteSetting>().Select(PublicSiteSettingsResponse.Selector).SingleAsync(ct));
}
