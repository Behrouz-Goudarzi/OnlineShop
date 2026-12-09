using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Identity.Domain;
using OnlineShop.Services.Identity.Persistence;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OnlineShop.Services.Identity;
using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Mail;
using System.Security.Cryptography;

using OnlineShop.Services.Identity.Features.Addresses;

namespace OnlineShop.Services.Identity.Features.Auth;

public static class AuthEndpoints
{
    private static readonly ConcurrentDictionary<string, OtpChallenge> OtpChallenges = new(StringComparer.OrdinalIgnoreCase);
    private const int MaxOtpChallenges = 10_000;
    private static readonly TimeSpan OtpRequestCooldown = TimeSpan.FromSeconds(60);

    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/auth/register", RegisterAsync).AllowAnonymous().RequireRateLimiting("auth");
        endpoints.MapPost("/api/auth/login", LoginAsync).AllowAnonymous().RequireRateLimiting("auth");
        endpoints.MapPost("/api/auth/login/backoffice", LoginBackOfficeAsync).AllowAnonymous().RequireRateLimiting("auth");
        endpoints.MapPost("/api/auth/otp/request", RequestOtpAsync).AllowAnonymous().RequireRateLimiting("otp-request");
        endpoints.MapPost("/api/auth/otp/verify", VerifyOtpAsync).AllowAnonymous().RequireRateLimiting("otp-verify");
        endpoints.MapPost("/api/auth/otp/verify/backoffice", VerifyOtpBackOfficeAsync).AllowAnonymous().RequireRateLimiting("otp-verify");
        endpoints.MapPost("/api/auth/refresh", RefreshAsync).AllowAnonymous().RequireRateLimiting("refresh");
        endpoints.MapPost("/api/auth/logout", RevokeAsync).AllowAnonymous().RequireRateLimiting("refresh");
        endpoints.MapImpersonationEndpoints();
        endpoints.MapGet("/api/auth/me", [Authorize] (ClaimsPrincipal principal, UserManager<ApplicationUser> users) => Results.Ok(new { Id = principal.FindFirstValue(ClaimTypes.NameIdentifier), Email = principal.FindFirstValue(ClaimTypes.Email), Name = principal.Identity?.Name, DisplayName = principal.Identity?.Name, Roles = principal.FindAll(ClaimTypes.Role).Select(x => x.Value) }));
        endpoints.MapPut("/api/auth/me", UpdateProfileAsync).RequireAuthorization();
        endpoints.MapPost("/api/auth/change-password", ChangePasswordAsync).RequireAuthorization();
        endpoints.MapAddressEndpoints();
        endpoints.MapGet("/api/users", [Authorize(Policy = "BackOffice")] async (UserManager<ApplicationUser> users) => Results.Ok(await users.Users.OrderBy(x => x.Email).Select(x => new { x.Id, x.Email, x.DisplayName, x.IsActive }).ToListAsync()));
        return endpoints;
    }

    private static async Task<IResult> RegisterAsync(RegisterRequest request, UserManager<ApplicationUser> users)
    {
        var email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        var displayName = request.DisplayName?.Trim() ?? string.Empty;
        if (email.Length is 0 or > 256 || !MailAddress.TryCreate(email, out _))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["Email"] = ["ایمیل معتبر نیست."] });
        if (displayName.Length is 0 or > 200)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["DisplayName"] = ["نام نمایشی الزامی است."] });

        var user = new ApplicationUser { Id = Guid.NewGuid(), UserName = email, Email = email, DisplayName = displayName, LockoutEnabled = true };
        var result = await users.CreateAsync(user, request.Password);
        if (!result.Succeeded) return Results.ValidationProblem(result.Errors.GroupBy(x => x.Code).ToDictionary(x => x.Key, x => x.Select(e => e.Description).ToArray()));
        await users.AddToRoleAsync(user, "Customer");
        return Results.Created($"/api/auth/users/{user.Id}", new { user.Id, user.Email, user.DisplayName });
    }

    private static async Task<IResult> RequestOtpAsync(OtpRequest request, UserManager<ApplicationUser> users, IHostEnvironment environment, ILoggerFactory loggerFactory)
    {
        var email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        var user = await users.FindByEmailAsync(email);
        string? code = null;
        if (user is not null && user.IsActive)
        {
            var now = DateTimeOffset.UtcNow;
            var coolingDown = OtpChallenges.TryGetValue(email, out var existing)
                              && existing.CreatedAt + OtpRequestCooldown > now;
            if (!coolingDown)
            {
                PruneOtpChallenges(now);
                if (OtpChallenges.Count < MaxOtpChallenges)
                {
                    code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString(CultureInfo.InvariantCulture);
                    var salt = RandomNumberGenerator.GetBytes(16);
                    OtpChallenges[email] = new(
                        Convert.ToBase64String(DeriveOtpHash(code, salt)),
                        Convert.ToBase64String(salt),
                        now.AddMinutes(5),
                        0,
                        now);
                }
            }
            loggerFactory.CreateLogger("Identity.Otp").LogDebug("OTP challenge generated.");
        }

        // A real deployment should deliver the code through an SMS/email provider. Returning it is development-only.
        return environment.IsDevelopment()
            ? Results.Ok(new { message = "کد یک‌بارمصرف ایجاد شد.", developmentCode = user is not null && user.IsActive ? code : null })
            : Results.Ok(new { message = "اگر حساب فعال باشد، کد یک‌بارمصرف ارسال می‌شود." });
    }

    private static async Task<IResult> LoginBackOfficeAsync(LoginRequest request, UserManager<ApplicationUser> users, IdentityDbContext db, IConfiguration configuration)
    {
        var user = await users.FindByEmailAsync(request.Email?.Trim() ?? string.Empty);
        if (user is null || !user.IsActive) return Results.Unauthorized();
        if (await users.IsLockedOutAsync(user)) return LockedOut();
        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            await users.AccessFailedAsync(user);
            return Results.Unauthorized();
        }
        if (!await IsBackOfficeUserAsync(users, user)) return Results.Unauthorized();
        await users.ResetAccessFailedCountAsync(user);
        return Results.Ok(await IssueAsync(user, users, db, configuration));
    }

    private static async Task<IResult> VerifyOtpAsync(OtpLoginRequest request, UserManager<ApplicationUser> users, IdentityDbContext db, IConfiguration configuration)
        => await VerifyOtpCoreAsync(request, users, db, configuration, false);

    private static async Task<IResult> VerifyOtpBackOfficeAsync(OtpLoginRequest request, UserManager<ApplicationUser> users, IdentityDbContext db, IConfiguration configuration)
        => await VerifyOtpCoreAsync(request, users, db, configuration, true);

    private static async Task<IResult> VerifyOtpCoreAsync(OtpLoginRequest request, UserManager<ApplicationUser> users, IdentityDbContext db, IConfiguration configuration, bool backOfficeOnly)
    {
        var email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        if (!OtpChallenges.TryGetValue(email, out var challenge) || challenge.ExpiresAt < DateTimeOffset.UtcNow || challenge.Attempts >= 5)
            return Results.Unauthorized();
        OtpChallenges[email] = challenge with { Attempts = challenge.Attempts + 1 };
        if (!VerifyOtp(request.Code, challenge))
            return Results.Unauthorized();
        OtpChallenges.TryRemove(email, out _);
        var user = await users.FindByEmailAsync(email);
        if (user is null || !user.IsActive || backOfficeOnly && !await IsBackOfficeUserAsync(users, user))
            return Results.Unauthorized();
        if (await users.IsLockedOutAsync(user)) return LockedOut();
        await users.ResetAccessFailedCountAsync(user);
        return Results.Ok(await IssueAsync(user, users, db, configuration));
    }

    /// <summary>The panel accepts full back-office staff and warehouse keepers.</summary>
    private static async Task<bool> IsBackOfficeUserAsync(UserManager<ApplicationUser> users, ApplicationUser user) =>
        await users.IsInRoleAsync(user, "BackOffice") || await users.IsInRoleAsync(user, "Warehouse") || await users.IsInRoleAsync(user, "Admin");

    private static async Task<IResult> UpdateProfileAsync(ProfileRequest request, ClaimsPrincipal principal, UserManager<ApplicationUser> users)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null) return Results.Unauthorized();
        if (string.IsNullOrWhiteSpace(request.DisplayName)) return Results.BadRequest(new { message = "نام نمایشی الزامی است." });
        user.DisplayName = request.DisplayName.Trim();
        var result = await users.UpdateAsync(user);
        return result.Succeeded ? Results.Ok(new { user.Id, user.Email, user.DisplayName })
            : Results.ValidationProblem(result.Errors.GroupBy(x => x.Code).ToDictionary(x => x.Key, x => x.Select(e => e.Description).ToArray()));
    }

    private static async Task<IResult> ChangePasswordAsync(ChangePasswordRequest request, ClaimsPrincipal principal, UserManager<ApplicationUser> users, IdentityDbContext db)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null) return Results.Unauthorized();
        await using var transaction = await db.Database.BeginTransactionAsync();
        await AcquireUserSessionLockAsync(db, user.Id);
        var result = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (result.Succeeded)
        {
            await RevokeAllRefreshTokensAsync(db, user.Id);
            await transaction.CommitAsync();
        }
        else
        {
            await transaction.RollbackAsync();
        }
        return result.Succeeded ? Results.Ok(new { message = "رمز عبور تغییر کرد." })
            : Results.ValidationProblem(result.Errors.GroupBy(x => x.Code).ToDictionary(x => x.Key, x => x.Select(e => e.Description).ToArray()));
    }

    private static async Task<IResult> LoginAsync(LoginRequest request, UserManager<ApplicationUser> users, IdentityDbContext db, IConfiguration configuration)
    {
        var user = await users.FindByEmailAsync(request.Email?.Trim() ?? string.Empty);
        if (user is null || !user.IsActive) return Results.Unauthorized();
        if (await users.IsLockedOutAsync(user)) return LockedOut();
        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            await users.AccessFailedAsync(user);
            return Results.Unauthorized();
        }
        await users.ResetAccessFailedCountAsync(user);
        return Results.Ok(await IssueAsync(user, users, db, configuration));
    }

    private static async Task<IResult> RefreshAsync(RefreshRequest request, UserManager<ApplicationUser> users, IdentityDbContext db, IConfiguration configuration)
    {
        var hash = Hash(request.RefreshToken ?? string.Empty);
        await using var transaction = await db.Database.BeginTransactionAsync();
        var userId = await db.RefreshTokens.AsNoTracking()
            .Where(x => x.TokenHash == hash)
            .Select(x => (Guid?)x.UserId)
            .SingleOrDefaultAsync();
        if (userId is null)
        {
            await transaction.CommitAsync();
            return Results.Unauthorized();
        }

        // Serialize rotations and password-change revocation across every session for this user.
        await AcquireUserSessionLockAsync(db, userId.Value);
        var stored = await db.RefreshTokens.Include(x => x.User).SingleOrDefaultAsync(x => x.TokenHash == hash);
        if (stored is null || !stored.User.IsActive)
        {
            await transaction.CommitAsync();
            return Results.Unauthorized();
        }
        if (stored.RevokedAt is not null)
        {
            // Reuse of a rotated token means that session's family may have leaked.
            // Keep independent device sessions alive.
            await RevokeSessionRefreshTokensAsync(db, stored.UserId, stored.SessionId);
            await transaction.CommitAsync();
            return Results.Unauthorized();
        }
        if (stored.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            await transaction.CommitAsync();
            return Results.Unauthorized();
        }
        stored.RevokedAt = DateTimeOffset.UtcNow;
        var response = await IssueAsync(stored.User, users, db, configuration, sessionId: stored.SessionId);
        await transaction.CommitAsync();
        return Results.Ok(response);
    }

    /// <summary>
    /// Revokes a refresh token on sign out so a copied value cannot be replayed. Anonymous on
    /// purpose: an expired access token must not prevent the client from releasing its session.
    /// </summary>
    private static async Task<IResult> RevokeAsync(RefreshRequest request, IdentityDbContext db)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken)) return Results.NoContent();
        var hash = Hash(request.RefreshToken);
        var stored = await db.RefreshTokens.SingleOrDefaultAsync(x => x.TokenHash == hash && x.RevokedAt == null);
        if (stored is not null)
        {
            stored.RevokedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync();
        }
        return Results.NoContent();
    }

    /// <summary>
    /// Issues a signed access token (and, unless <paramref name="persistRefresh"/> is false, a fresh
    /// refresh token) for <paramref name="user"/>. <paramref name="extraClaims"/> lets the caller stamp
    /// an audited, read-only impersonation marker on the token; the token still validates only because
    /// it carries the API signing key, so the marker cannot be forged by a client.
    /// </summary>
    internal static async Task<TokenResponse> IssueAsync(ApplicationUser user, UserManager<ApplicationUser> users,
        IdentityDbContext db, IConfiguration configuration, IReadOnlyList<Claim>? extraClaims = null,
        TimeSpan? lifetime = null, bool persistRefresh = true, Guid? sessionId = null)
    {
        sessionId ??= Guid.NewGuid();
        var issuer = configuration["Authentication:Issuer"] ?? "OnlineShop.Api";
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(IdentityRegistration.GetSigningKey(configuration)));
        var roles = await users.GetRolesAsync(user);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), ClaimValueTypes.Integer64),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(IdentityRegistration.SessionIdClaimType, sessionId.Value.ToString("D")),
            new(ClaimTypes.Email, user.Email!),
            new(ClaimTypes.Name, user.DisplayName)
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        if (extraClaims is { Count: > 0 }) claims.AddRange(extraClaims);
        var expires = DateTime.UtcNow.Add(lifetime ?? TimeSpan.FromMinutes(15));
        var access = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(issuer, issuer, claims, expires: expires, signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));
        if (!persistRefresh)
            return new(access, string.Empty, expires);
        var rawRefresh = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            SessionId = sessionId.Value,
            TokenHash = Hash(rawRefresh),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(14)
        });
        await db.SaveChangesAsync();
        return new(access, rawRefresh, expires);
    }
    private static async Task RevokeAllRefreshTokensAsync(IdentityDbContext db, Guid userId)
    {
        var now = DateTimeOffset.UtcNow;
        var active = await db.RefreshTokens.Where(x => x.UserId == userId && x.RevokedAt == null).ToListAsync();
        if (active.Count == 0) return;
        foreach (var token in active) token.RevokedAt = now;
        await db.SaveChangesAsync();
    }

    private static async Task RevokeSessionRefreshTokensAsync(IdentityDbContext db, Guid userId, Guid sessionId)
    {
        var now = DateTimeOffset.UtcNow;
        var active = await db.RefreshTokens
            .Where(x => x.UserId == userId && x.SessionId == sessionId && x.RevokedAt == null)
            .ToListAsync();
        if (active.Count == 0) return;
        foreach (var token in active) token.RevokedAt = now;
        await db.SaveChangesAsync();
    }

    private static async Task AcquireUserSessionLockAsync(IdentityDbContext db, Guid userId)
    {
        var resource = $"identity.user-sessions.{userId:N}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @result < 0
            BEGIN
                DECLARE @message nvarchar(400) = CONCAT(N'Could not take the identity session lock (code ', @result, N').');
                THROW 51000, @message, 1;
            END
            """);
    }

    private static void PruneOtpChallenges(DateTimeOffset now)
    {
        foreach (var entry in OtpChallenges)
            if (entry.Value.ExpiresAt <= now)
                OtpChallenges.TryRemove(entry.Key, out _);
    }

    private static bool VerifyOtp(string? code, OtpChallenge challenge)
    {
        try
        {
            var salt = Convert.FromBase64String(challenge.Salt);
            var expected = Convert.FromBase64String(challenge.CodeHash);
            var actual = DeriveOtpHash(code?.Trim() ?? string.Empty, salt);
            return CryptographicOperations.FixedTimeEquals(expected, actual);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static byte[] DeriveOtpHash(string code, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(code, salt, 100_000, HashAlgorithmName.SHA256, 32);

    private static IResult LockedOut() =>
        Results.Problem(
            title: "حساب کاربری قفل شده است",
            detail: "به دلیل تلاش‌های ناموفق، حساب موقتاً قفل شده است. لطفاً بعداً دوباره تلاش کنید.",
            statusCode: StatusCodes.Status423Locked);

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}

public sealed record RegisterRequest(string Email, string Password, string DisplayName);
public sealed record LoginRequest(string Email, string Password);
public sealed record RefreshRequest(string RefreshToken);
public sealed record OtpRequest(string Email);
public sealed record OtpLoginRequest(string Email, string Code);
public sealed record ProfileRequest(string DisplayName);
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public sealed record TokenResponse(string AccessToken, string RefreshToken, DateTime ExpiresAt);

internal sealed record OtpChallenge(string CodeHash, string Salt, DateTimeOffset ExpiresAt, int Attempts, DateTimeOffset CreatedAt);
