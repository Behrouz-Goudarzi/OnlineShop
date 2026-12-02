using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OnlineShop.Services.Loyalty.Domain.LoyaltyClub;
using OnlineShop.Services.Loyalty.Domain.LoyaltyClub.Enumerations;
using OnlineShop.Services.Loyalty.Persistence;

namespace OnlineShop.Services.Loyalty.Features.LoyaltyClub;

internal sealed record LoyaltyPointRow(Guid Id, int Points, string Kind, string Reference, DateTimeOffset CreatedAt);

internal sealed record LoyaltyView(int Points, string Tier, decimal WindowSpend, decimal NextTierThreshold,
    string? NextTier, IReadOnlyList<LoyaltyPointRow> Recent);

internal sealed record LoyaltyAdjustRequest(int Points, string? Reason);

/// <summary>
/// D-38: the customer sees their points, tier and how far the next tier is; the back office may
/// adjust points with a reason. Earning happens on a paid order through <see cref="LoyaltyService"/>.
/// </summary>
internal static class LoyaltyEndpoints
{
    internal static IEndpointRouteBuilder MapLoyaltyClubEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var customer = endpoints.MapGroup("/api/loyalty").RequireAuthorization("CustomerOrBackOffice");
        customer.MapGet("", GetMineAsync).WithName("GetMyLoyalty");

        var admin = endpoints.MapGroup("/api/admin/loyalty").RequireAuthorization("BackOffice");
        admin.MapGet("/{userId:guid}", GetForUserAsync).WithName("GetCustomerLoyalty");
        admin.MapPost("/{userId:guid}/adjust", AdjustAsync).WithName("AdjustLoyaltyPoints");
        return endpoints;
    }

    private static async Task<IResult> GetMineAsync(ClaimsPrincipal principal, LoyaltyDbContext db,
        LoyaltyService club, IOptions<LoyaltyOptions> options, CancellationToken cancellationToken)
    {
        var userId = UserId(principal);
        if (userId is null) return Results.Forbid();
        return Results.Ok(await BuildAsync(userId.Value, db, club, options.Value, cancellationToken));
    }

    private static async Task<IResult> GetForUserAsync(Guid userId, LoyaltyDbContext db, LoyaltyService club,
        IOptions<LoyaltyOptions> options, CancellationToken cancellationToken) =>
        Results.Ok(await BuildAsync(userId, db, club, options.Value, cancellationToken));

    private static async Task<IResult> AdjustAsync(Guid userId, LoyaltyAdjustRequest request, LoyaltyDbContext db,
        LoyaltyService club, CancellationToken cancellationToken)
    {
        if (request.Points == 0)
            return Results.Problem("تعداد امتیاز باید صفر نباشد.", statusCode: StatusCodes.Status400BadRequest);
        var account = await club.EnsureAccountAsync(userId, cancellationToken);
        var now = DateTimeOffset.UtcNow;
        if (request.Points > 0) account.ApplyEarn(request.Points, 0, account.Tier, now);
        else account.ApplyClawback(-request.Points, now);
        db.Set<LoyaltyTransaction>().Add(LoyaltyTransaction.Create(account.Id, userId, request.Points,
            LoyaltyTransactionKind.Adjustment, request.Reason ?? "اصلاح دستی",
            $"adjust:{Guid.NewGuid():N}", now));
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new { points = account.Points, tier = account.Tier.ToString() });
    }

    private static async Task<LoyaltyView> BuildAsync(Guid userId, LoyaltyDbContext db, LoyaltyService club,
        LoyaltyOptions settings, CancellationToken cancellationToken)
    {
        var account = await db.Set<LoyaltyAccount>().AsNoTracking()
            .FirstOrDefaultAsync(row => row.UserId == userId, cancellationToken);
        var rows = await db.Set<LoyaltyTransaction>().AsNoTracking()
            .Where(row => row.UserId == userId)
            .OrderByDescending(row => row.CreatedAt)
            .Take(20)
            .Select(row => new LoyaltyPointRow(row.Id, row.Points, row.Kind.ToString(), row.Reference, row.CreatedAt))
            .ToListAsync(cancellationToken);
        if (account is null)
            return new LoyaltyView(0, LoyaltyTier.Bronze.ToString(), 0, settings.SilverThreshold,
                LoyaltyTier.Silver.ToString(), rows);

        var tiers = club.TierTable().OrderBy(item => item.Threshold).ToList();
        var nextIndex = tiers.FindIndex(item => item.Threshold > account.WindowSpend);
        var nextThreshold = nextIndex >= 0 ? tiers[nextIndex].Threshold : 0;
        var nextTier = nextIndex >= 0 ? tiers[nextIndex].Tier.ToString() : null;
        return new LoyaltyView(account.Points, account.Tier.ToString(), account.WindowSpend, nextThreshold,
            nextTier, rows);
    }

    private static Guid? UserId(ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
