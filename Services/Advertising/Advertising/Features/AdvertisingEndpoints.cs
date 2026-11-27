using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Advertising.Domain;
using OnlineShop.Services.Advertising.Persistence;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Advertising.Features;

internal static class AdvertisingEndpoints
{
    public static IEndpointRouteBuilder MapAdvertisingApiEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/advertising/placements/{placement}", GetPlacementAsync).AllowAnonymous();
        endpoints.MapPost("/api/advertising/campaigns/{id:guid}/impression", (Guid id, IAdvertisingDbContext db, CancellationToken ct) => TrackAsync(id, db, ct, x => x.RecordImpression())).AllowAnonymous().RequireRateLimiting("public-write");
        endpoints.MapPost("/api/advertising/campaigns/{id:guid}/click", (Guid id, IAdvertisingDbContext db, CancellationToken ct) => TrackAsync(id, db, ct, x => x.RecordClick())).AllowAnonymous().RequireRateLimiting("public-write");
        endpoints.MapGet("/api/admin/advertising/campaigns", ListCampaignsAsync).RequireAuthorization("BackOffice");
        endpoints.MapPost("/api/admin/advertising/campaigns", CreateCampaignAsync).RequireAuthorization("BackOffice").AddEndpointFilter<ValidationEndpointFilter<CampaignRequest>>();
        endpoints.MapPut("/api/admin/advertising/campaigns/{id:guid}", UpdateCampaignAsync).RequireAuthorization("BackOffice").AddEndpointFilter<ValidationEndpointFilter<CampaignRequest>>();
        endpoints.MapPost("/api/admin/advertising/campaigns/{id:guid}/activate", (Guid id, IAdvertisingDbContext db, CancellationToken ct) => ChangeStatusAsync(id, db, ct, x => x.Activate())).RequireAuthorization("BackOffice");
        endpoints.MapPost("/api/admin/advertising/campaigns/{id:guid}/pause", (Guid id, IAdvertisingDbContext db, CancellationToken ct) => ChangeStatusAsync(id, db, ct, x => x.Pause())).RequireAuthorization("BackOffice");
        endpoints.MapPost("/api/admin/advertising/campaigns/{id:guid}/archive", (Guid id, IAdvertisingDbContext db, CancellationToken ct) => ChangeStatusAsync(id, db, ct, x => x.Archive())).RequireAuthorization("BackOffice");
        endpoints.MapGet("/api/admin/advertising/policy", GetPolicyAsync).RequireAuthorization("BackOffice");
        endpoints.MapPut("/api/admin/advertising/policy", UpdatePolicyAsync).RequireAuthorization("BackOffice").AddEndpointFilter<ValidationEndpointFilter<AdvertisingPolicyRequest>>();
        return endpoints;
    }

    private static async Task<IResult> GetPlacementAsync(Placement placement, Guid? productId, Guid? contentPageId, IAdvertisingDbContext db, CancellationToken ct)
    {
        var policy = await db.Policies.AsNoTracking().SingleOrDefaultAsync(ct) ?? new AdvertisingPolicy();
        if (!policy.Enabled) return Results.Ok(Array.Empty<CampaignResponse>());
        var now = DateTimeOffset.UtcNow;
        var campaigns = await db.Campaigns.AsNoTracking().Where(x => x.Status == CampaignStatus.Active && x.Placement == placement && x.StartAt <= now && x.EndAt > now
            && (placement != Placement.Product || x.ProductId == productId) && (placement != Placement.ContentPage || x.ContentPageId == contentPageId)
            && (x.MaxImpressions == 0 || x.Impressions < x.MaxImpressions) && (x.MaxClicks == 0 || x.Clicks < x.MaxClicks))
            .OrderByDescending(x => x.Priority).ThenBy(x => x.StartAt).Take(policy.MaxAdsPerPlacement).ToListAsync(ct);
        return Results.Ok(campaigns.Select(x => x.ToResponse(policy.RequireDisclosure)).ToList());
    }
    private static async Task<IResult> TrackAsync(Guid id, IAdvertisingDbContext db, CancellationToken ct, Action<Campaign> track)
    { var campaign = await db.Campaigns.SingleOrDefaultAsync(x => x.Id == id, ct); if (campaign is null) return Results.NotFound(); track(campaign); await db.SaveChangesAsync(ct); return Results.NoContent(); }

    private static async Task<IResult> ListCampaignsAsync(IAdvertisingDbContext db, CancellationToken ct) => Results.Ok((await db.Campaigns.AsNoTracking().OrderByDescending(x => x.UpdatedAt).ToListAsync(ct)).Select(x => x.ToResponse()).ToList());

    private static async Task<IResult> CreateCampaignAsync(CampaignRequest request, IAdvertisingDbContext db, IProductSnapshotReader products, IContentPageSnapshotReader contentPages, CancellationToken ct)
    { if (await ValidateTargetAsync(request, products, contentPages, ct) is { } problem) return Results.Problem(problem, statusCode: StatusCodes.Status400BadRequest); var campaign = Campaign.Create(request.Name, request.Title, request.Description, request.ImageUrl, request.TargetUrl, request.Placement, request.ProductId, request.ContentPageId, request.StartAt, request.EndAt, request.Priority, request.MaxImpressions, request.MaxClicks); db.Campaigns.Add(campaign); await db.SaveChangesAsync(ct); return Results.Created($"/api/admin/advertising/campaigns/{campaign.Id}", campaign.ToResponse()); }

    private static async Task<IResult> UpdateCampaignAsync(Guid id, CampaignRequest request, IAdvertisingDbContext db, IProductSnapshotReader products, IContentPageSnapshotReader contentPages, CancellationToken ct)
    { if (await ValidateTargetAsync(request, products, contentPages, ct) is { } problem) return Results.Problem(problem, statusCode: StatusCodes.Status400BadRequest); var campaign = await db.Campaigns.SingleOrDefaultAsync(x => x.Id == id, ct); if (campaign is null) return Results.NotFound(); campaign.Update(request.Name, request.Title, request.Description, request.ImageUrl, request.TargetUrl, request.Placement, request.ProductId, request.ContentPageId, request.StartAt, request.EndAt, request.Priority, request.MaxImpressions, request.MaxClicks); await db.SaveChangesAsync(ct); return Results.Ok(campaign.ToResponse()); }

    /// <summary>
    /// The product and the page belong to Catalog and Content, so their existence is cross-context
    /// data. It is checked at the write boundary because Advertising cannot enforce it as an invariant.
    /// Returns a Persian message for the first broken target, or null when the target resolves.
    /// </summary>
    private static async Task<string?> ValidateTargetAsync(CampaignRequest request, IProductSnapshotReader products, IContentPageSnapshotReader contentPages, CancellationToken ct)
    {
        if (request.Placement == Placement.Product && request.ProductId is { } productId)
        {
            if (await products.GetAsync(productId, ct) is null)
                return "محصول انتخاب‌شده برای کمپین یافت نشد یا منتشر نشده است.";
        }
        if (request.Placement == Placement.ContentPage && request.ContentPageId is { } pageId)
        {
            var page = await contentPages.GetAsync(pageId, ct);
            if (page is null || !page.IsPublished)
                return "صفحهٔ محتوای انتخاب‌شده برای کمپین یافت نشد یا منتشر نشده است.";
        }
        return null;
    }

    private static async Task<IResult> ChangeStatusAsync(Guid id, IAdvertisingDbContext db, CancellationToken ct, Action<Campaign> change)
    { var campaign = await db.Campaigns.SingleOrDefaultAsync(x => x.Id == id, ct); if (campaign is null) return Results.NotFound(); change(campaign); await db.SaveChangesAsync(ct); return Results.Ok(campaign.ToResponse()); }

    private static async Task<IResult> GetPolicyAsync(IAdvertisingDbContext db, CancellationToken ct) => Results.Ok((await db.Policies.AsNoTracking().SingleOrDefaultAsync(ct) ?? new AdvertisingPolicy()).ToResponse());
    private static async Task<IResult> UpdatePolicyAsync(AdvertisingPolicyRequest request, IAdvertisingDbContext db, CancellationToken ct)
    { var policy = await db.Policies.SingleOrDefaultAsync(ct); if (policy is null) { policy = new AdvertisingPolicy(); db.Policies.Add(policy); } policy.Update(request.Enabled, request.RequireDisclosure, request.MaxAdsPerPlacement, request.DefaultDurationDays, request.FrequencyCapHours); await db.SaveChangesAsync(ct); return Results.Ok(policy.ToResponse()); }
}
