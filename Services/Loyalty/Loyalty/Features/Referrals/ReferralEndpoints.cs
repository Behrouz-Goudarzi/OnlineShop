using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OnlineShop.Services.Loyalty.Domain.Referrals;
using OnlineShop.Services.Loyalty.Domain.Referrals.Enumerations;
using OnlineShop.Services.Loyalty.Persistence;

namespace OnlineShop.Services.Loyalty.Features.Referrals;

internal sealed record ReferralMeView(string Code, int Invited, int Rewarded, int Pending, int PointsEarned);

internal sealed record ClaimReferralRequest(string Code);

internal sealed record ReferralReportRow(Guid Id, string Code, Guid InviterUserId, Guid InviteeUserId,
    string Status, int InviterPoints, int InviteePoints, DateTimeOffset CreatedAt, DateTimeOffset? RewardedAt);

/// <summary>
/// D-39: every customer has one code. A claim from the same account as the inviter is refused, and
/// the invitee is unique, so a second claim cannot pay a second reward. The reward itself is paid by
/// <see cref="LoyaltyService.RewardReferralAsync"/> when the invitee's first order is paid.
/// </summary>
internal static class ReferralEndpoints
{
    internal static IEndpointRouteBuilder MapReferralEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var customer = endpoints.MapGroup("/api/referrals").RequireAuthorization("CustomerOrBackOffice");
        customer.MapGet("/me", GetMineAsync).WithName("GetMyReferral");
        customer.MapPost("/claim", ClaimAsync).WithName("ClaimReferral");

        var admin = endpoints.MapGroup("/api/admin/referrals").RequireAuthorization("BackOffice");
        admin.MapGet("", ReportAsync).WithName("ReferralReport");
        return endpoints;
    }

    private static async Task<IResult> GetMineAsync(ClaimsPrincipal principal, LoyaltyDbContext db,
        IOptions<LoyaltyOptions> options, CancellationToken cancellationToken)
    {
        var userId = UserId(principal);
        if (userId is null) return Results.Forbid();
        var code = await EnsureCodeAsync(userId.Value, db, cancellationToken);
        var rows = await db.Set<Referral>().AsNoTracking()
            .Where(row => row.InviterUserId == userId)
            .ToListAsync(cancellationToken);
        var rewarded = rows.Where(row => row.Status == ReferralStatus.Rewarded).ToList();
        return Results.Ok(new ReferralMeView(code.Code, rows.Count,
            rewarded.Count, rows.Count - rewarded.Count,
            rewarded.Sum(row => row.InviterPoints)));
    }

    private static async Task<IResult> ClaimAsync(ClaimReferralRequest request, ClaimsPrincipal principal,
        LoyaltyDbContext db, IOptions<LoyaltyOptions> options, CancellationToken cancellationToken)
    {
        var userId = UserId(principal);
        if (userId is null) return Results.Forbid();
        var normalized = (request.Code ?? string.Empty).Trim().ToUpperInvariant();
        if (normalized.Length == 0)
            return Results.Problem("کد معرف را وارد کنید.", statusCode: StatusCodes.Status400BadRequest);

        var code = await db.Set<ReferralCode>().AsNoTracking()
            .FirstOrDefaultAsync(row => row.Code == normalized, cancellationToken);
        if (code is null) return Results.NotFound();

        // Self-referral is the first abuse to block: the inviter cannot be the invitee.
        var status = code.UserId == userId ? ReferralStatus.Rejected : ReferralStatus.Pending;
        if (await db.Set<Referral>().AnyAsync(row => row.InviteeUserId == userId.Value, cancellationToken))
            return Results.Problem("این حساب قبلاً از یک کد معرف استفاده کرده است.",
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["code"] = "referral.already_claimed" });

        var referral = Referral.Create(code.Id, code.UserId, userId.Value, status, DateTimeOffset.UtcNow);
        db.Set<Referral>().Add(referral);
        await db.SaveChangesAsync(cancellationToken);
        if (status == ReferralStatus.Rejected)
            return Results.Problem("استفاده از کد معرف خودتان مجاز نیست.",
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["code"] = "referral.self_referral" });
        return Results.Ok(new { status = referral.Status.ToString(), reward = options.Value.ReferralInviteePoints });
    }

    private static async Task<IResult> ReportAsync(LoyaltyDbContext db, int? skip, int? take,
        CancellationToken cancellationToken)
    {
        var rows = await db.Set<Referral>().AsNoTracking()
            .OrderByDescending(row => row.CreatedAt)
            .Skip(Math.Max(0, skip ?? 0)).Take(Math.Clamp(take ?? 100, 1, 500))
            .Select(row => new ReferralReportRow(row.Id,
                db.Set<ReferralCode>().Where(code => code.Id == row.ReferralCodeId).Select(code => code.Code).First(),
                row.InviterUserId, row.InviteeUserId, row.Status.ToString(), row.InviterPoints, row.InviteePoints,
                row.CreatedAt, row.RewardedAt))
            .ToListAsync(cancellationToken);
        return Results.Ok(rows);
    }

    private static async Task<ReferralCode> EnsureCodeAsync(Guid userId, LoyaltyDbContext db,
        CancellationToken cancellationToken)
    {
        var existing = await db.Set<ReferralCode>().AsNoTracking()
            .FirstOrDefaultAsync(row => row.UserId == userId, cancellationToken);
        if (existing is not null) return existing;

        var code = ReferralCode.Create(userId, await NewCodeAsync(db, cancellationToken), DateTimeOffset.UtcNow);
        db.Set<ReferralCode>().Add(code);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return code;
        }
        catch (DbUpdateException)
        {
            db.Entry(code).State = EntityState.Detached;
            return await db.Set<ReferralCode>().AsNoTracking()
                .FirstAsync(row => row.UserId == userId, cancellationToken);
        }
    }

    private static async Task<string> NewCodeAsync(LoyaltyDbContext db, CancellationToken cancellationToken)
    {
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var candidate = string.Create(8, alphabet,
                (span, chars) => { for (var i = 0; i < span.Length; i++) span[i] = chars[Random.Shared.Next(chars.Length)]; });
            if (!await db.Set<ReferralCode>().AnyAsync(row => row.Code == candidate, cancellationToken))
                return candidate;
        }
        return $"REF{Guid.NewGuid():N}"[..11].ToUpperInvariant();
    }

    private static Guid? UserId(ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
