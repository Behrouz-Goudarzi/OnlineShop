using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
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
using System.Security.Cryptography;

namespace OnlineShop.Services.Identity.Features.Auth;

public static class AuthEndpoints
{
    private static readonly ConcurrentDictionary<string, OtpChallenge> OtpChallenges = new(StringComparer.OrdinalIgnoreCase);

    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/auth/register", async (RegisterRequest request, UserManager<ApplicationUser> users) =>
        {
            var user = new ApplicationUser { Id = Guid.NewGuid(), UserName = request.Email, Email = request.Email, DisplayName = request.DisplayName };
            var result = await users.CreateAsync(user, request.Password);
            if (!result.Succeeded) return Results.ValidationProblem(result.Errors.GroupBy(x => x.Code).ToDictionary(x => x.Key, x => x.Select(e => e.Description).ToArray()));
            await users.AddToRoleAsync(user, "Customer");
            return Results.Created($"/api/auth/users/{user.Id}", new { user.Id, user.Email, user.DisplayName });
        }).AllowAnonymous();
        endpoints.MapPost("/api/auth/login", LoginAsync).AllowAnonymous();
        endpoints.MapPost("/api/auth/login/backoffice", LoginBackOfficeAsync).AllowAnonymous();
        endpoints.MapPost("/api/auth/otp/request", RequestOtpAsync).AllowAnonymous();
        endpoints.MapPost("/api/auth/otp/verify", VerifyOtpAsync).AllowAnonymous();
        endpoints.MapPost("/api/auth/otp/verify/backoffice", VerifyOtpBackOfficeAsync).AllowAnonymous();
        endpoints.MapPost("/api/auth/refresh", RefreshAsync).AllowAnonymous();
        endpoints.MapPost("/api/auth/logout", RevokeAsync).AllowAnonymous();
        endpoints.MapGet("/api/auth/me", [Authorize] (ClaimsPrincipal principal, UserManager<ApplicationUser> users) => Results.Ok(new { Id = principal.FindFirstValue(ClaimTypes.NameIdentifier), Email = principal.FindFirstValue(ClaimTypes.Email), Name = principal.Identity?.Name, DisplayName = principal.Identity?.Name, Roles = principal.FindAll(ClaimTypes.Role).Select(x => x.Value) }));
        endpoints.MapPut("/api/auth/me", UpdateProfileAsync).RequireAuthorization();
        endpoints.MapPost("/api/auth/change-password", ChangePasswordAsync).RequireAuthorization();
        endpoints.MapGet("/api/users", [Authorize(Policy = "BackOffice")] async (UserManager<ApplicationUser> users) => Results.Ok(await users.Users.OrderBy(x => x.Email).Select(x => new { x.Id, x.Email, x.DisplayName, x.IsActive }).ToListAsync()));
        return endpoints;
    }

    private static async Task<IResult> RequestOtpAsync(OtpRequest request, UserManager<ApplicationUser> users, IHostEnvironment environment, ILoggerFactory loggerFactory)
    {
        var email = request.Email.Trim();
        var user = await users.FindByEmailAsync(email);
        var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        if (user is not null && user.IsActive)
        {
            OtpChallenges[email] = new(Hash(code), DateTimeOffset.UtcNow.AddMinutes(5), 0);
            loggerFactory.CreateLogger("Identity.Otp").LogInformation("OTP generated for {Email}.", email);
        }

        // A real deployment should deliver the code through an SMS/email provider. Returning it is development-only.
        return environment.IsDevelopment()
            ? Results.Ok(new { message = "کد یک‌بارمصرف ایجاد شد.", developmentCode = user is not null && user.IsActive ? code : null })
            : Results.Ok(new { message = "اگر حساب فعال باشد، کد یک‌بارمصرف ارسال می‌شود." });
    }

    private static async Task<IResult> LoginBackOfficeAsync(LoginRequest request, UserManager<ApplicationUser> users, IdentityDbContext db, IConfiguration configuration)
    {
        var user = await users.FindByEmailAsync(request.Email);
        if (user is null || !user.IsActive || !await users.CheckPasswordAsync(user, request.Password) || !await IsBackOfficeUserAsync(users, user)) return Results.Unauthorized();
        return Results.Ok(await IssueAsync(user, users, db, configuration));
    }

    private static async Task<IResult> VerifyOtpAsync(OtpLoginRequest request, UserManager<ApplicationUser> users, IdentityDbContext db, IConfiguration configuration)
        => await VerifyOtpCoreAsync(request, users, db, configuration, false);

    private static async Task<IResult> VerifyOtpBackOfficeAsync(OtpLoginRequest request, UserManager<ApplicationUser> users, IdentityDbContext db, IConfiguration configuration)
        => await VerifyOtpCoreAsync(request, users, db, configuration, true);

    private static async Task<IResult> VerifyOtpCoreAsync(OtpLoginRequest request, UserManager<ApplicationUser> users, IdentityDbContext db, IConfiguration configuration, bool backOfficeOnly)
    {
        var email = request.Email.Trim();
        if (!OtpChallenges.TryGetValue(email, out var challenge) || challenge.ExpiresAt < DateTimeOffset.UtcNow || challenge.Attempts >= 5)
            return Results.Unauthorized();
        OtpChallenges[email] = challenge with { Attempts = challenge.Attempts + 1 };
        if (!CryptographicOperations.FixedTimeEquals(Convert.FromHexString(challenge.CodeHash), Convert.FromHexString(Hash(request.Code.Trim()))))
            return Results.Unauthorized();
        OtpChallenges.TryRemove(email, out _);
        var user = await users.FindByEmailAsync(email);
        return user is null || !user.IsActive || backOfficeOnly && !await IsBackOfficeUserAsync(users, user)
            ? Results.Unauthorized() : Results.Ok(await IssueAsync(user, users, db, configuration));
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

    private static async Task<IResult> ChangePasswordAsync(ChangePasswordRequest request, ClaimsPrincipal principal, UserManager<ApplicationUser> users)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null) return Results.Unauthorized();
        var result = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        return result.Succeeded ? Results.Ok(new { message = "رمز عبور تغییر کرد." })
            : Results.ValidationProblem(result.Errors.GroupBy(x => x.Code).ToDictionary(x => x.Key, x => x.Select(e => e.Description).ToArray()));
    }

    private static async Task<IResult> LoginAsync(LoginRequest request, UserManager<ApplicationUser> users, IdentityDbContext db, IConfiguration configuration)
    {
        var user = await users.FindByEmailAsync(request.Email);
        if (user is null || !user.IsActive || !await users.CheckPasswordAsync(user, request.Password)) return Results.Unauthorized();
        return Results.Ok(await IssueAsync(user, users, db, configuration));
    }

    private static async Task<IResult> RefreshAsync(RefreshRequest request, UserManager<ApplicationUser> users, IdentityDbContext db, IConfiguration configuration)
    {
        var hash = Hash(request.RefreshToken);
        var stored = await db.RefreshTokens.Include(x => x.User).SingleOrDefaultAsync(x => x.TokenHash == hash && x.RevokedAt == null && x.ExpiresAt > DateTimeOffset.UtcNow);
        if (stored is null || !stored.User.IsActive) return Results.Unauthorized();
        stored.RevokedAt = DateTimeOffset.UtcNow;
        var response = await IssueAsync(stored.User, users, db, configuration);
        await db.SaveChangesAsync();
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

    private static async Task<TokenResponse> IssueAsync(ApplicationUser user, UserManager<ApplicationUser> users, IdentityDbContext db, IConfiguration configuration)
    {
        var issuer = configuration["Authentication:Issuer"] ?? "OnlineShop.Api";
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(IdentityRegistration.GetSigningKey(configuration)));
        var roles = await users.GetRolesAsync(user);
        var claims = new List<Claim> { new(JwtRegisteredClaimNames.Sub, user.Id.ToString()), new(ClaimTypes.NameIdentifier, user.Id.ToString()), new(ClaimTypes.Email, user.Email!), new(ClaimTypes.Name, user.DisplayName) };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        var expires = DateTime.UtcNow.AddMinutes(15);
        var access = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(issuer, issuer, claims, expires: expires, signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));
        var rawRefresh = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        db.RefreshTokens.Add(new RefreshToken { Id = Guid.NewGuid(), UserId = user.Id, TokenHash = Hash(rawRefresh), ExpiresAt = DateTimeOffset.UtcNow.AddDays(14) });
        await db.SaveChangesAsync();
        return new(access, rawRefresh, expires);
    }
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

internal sealed record OtpChallenge(string CodeHash, DateTimeOffset ExpiresAt, int Attempts);
