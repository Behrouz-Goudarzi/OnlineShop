using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using OnlineShop.Services.Identity.Domain;
using OnlineShop.Services.Identity.Persistence;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Identity.Features.Auth;

/// <summary>
/// The claim names that mark an access token as an audit-logged impersonation of another account.
/// They live in the token, which is signed by the API, so a caller cannot add them by hand (§12).
/// </summary>
public static class ImpersonationClaims
{
    /// <summary>The id of the real administrator who started the impersonation.</summary>
    public const string ImpersonatorId = "impersonator_id";

    /// <summary>The e-mail of the real administrator, kept for the audit line without a second lookup.</summary>
    public const string ImpersonatorEmail = "impersonator_email";

    /// <summary>Present (and true) only on an impersonation token, so a global guard can block writes.</summary>
    public const string ReadOnly = "impersonation_read_only";
}

/// <summary>
/// §12: an administrator may look at a customer's or a colleague's account as they see it, but the
/// session is short-lived (15 minutes), carries no refresh token, is marked read-only in the token
/// itself, and every use of a mutating endpoint under it is refused. The start is recorded by the
/// back-office audit middleware because it is a POST under <c>/api/admin</c>.
/// </summary>
internal static class ImpersonationEndpoints
{
    private const int DefaultLifetimeMinutes = 15;

    internal static IEndpointRouteBuilder MapImpersonationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/admin/impersonate/{userId:guid}", StartAsync)
            .RequireAuthorization("AdminOnly")
            .RequireRateLimiting("auth")
            .WithName("StartImpersonation");
        return endpoints;
    }

    private static async Task<IResult> StartAsync(Guid userId, ClaimsPrincipal principal,
        UserManager<ApplicationUser> users, IdentityDbContext db, IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var actorId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(actorId, out var administratorId)) return Results.Unauthorized();
        if (!Guid.TryParse(principal.FindFirstValue(IdentityRegistration.SessionIdClaimType), out var sessionId))
            return Results.Unauthorized();

        // Impersonating yourself would not be an impersonation, and it would hide the actor behind
        // a second identity, so it is refused rather than silently accepted.
        if (administratorId == userId)
            return Results.Problem("نمی‌توان خودتان را جانشین کرد.", statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?> { ["code"] = ErrorCodes.RequestInvalid });

        var target = await users.FindByIdAsync(userId.ToString());
        if (target is null || !target.IsActive) return Results.NotFound();

        var claims = new List<Claim>
        {
            new(ImpersonationClaims.ImpersonatorId, administratorId.ToString()),
            new(ImpersonationClaims.ImpersonatorEmail, principal.FindFirstValue(ClaimTypes.Email) ?? string.Empty),
            new(ImpersonationClaims.ReadOnly, "true")
        };
        var minutes = Math.Clamp(configuration.GetValue("Impersonation:LifetimeMinutes", DefaultLifetimeMinutes), 1, 60);
        var lifetime = TimeSpan.FromMinutes(minutes);
        var token = await AuthEndpoints.IssueAsync(target, users, db, configuration, claims,
            lifetime, persistRefresh: false, sessionId: sessionId);

        return Results.Ok(new
        {
            accessToken = token.AccessToken,
            expiresAt = token.ExpiresAt,
            impersonatedUserId = target.Id,
            impersonatedEmail = target.Email,
            readOnly = true
        });
    }
}
