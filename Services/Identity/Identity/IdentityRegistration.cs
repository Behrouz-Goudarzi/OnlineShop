using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using OnlineShop.Services.Identity.Domain;
using OnlineShop.Services.Identity.Features.Auth;
using OnlineShop.Services.Identity.Features.Addresses;
using OnlineShop.Services.Identity.Persistence;
using OnlineShop.Shared.Contracts;
using System.Security.Claims;
using System.Text;

namespace OnlineShop.Services.Identity;

public static class IdentityRegistration
{
    public const string SessionIdClaimType = "sid";
    private const string DevelopmentSigningKey = "development-only-signing-key-not-for-production";

    public static IServiceCollection AddIdentityService(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var connection = configuration.GetConnectionString("Identity");
        if (string.IsNullOrWhiteSpace(connection))
            throw new InvalidOperationException("ConnectionStrings:Identity تنظیم نشده است.");
        var signingKey = GetSigningKey(configuration);
        if (!environment.IsDevelopment() && signingKey == DevelopmentSigningKey)
            throw new InvalidOperationException("Authentication:SigningKey باید در محیط‌های غیر Development از secret خارجی تأمین شود.");
        var issuer = configuration["Authentication:Issuer"] ?? "OnlineShop.Api";
        services.AddDbContext<IdentityDbContext>(options => options.UseSqlServer(connection));
        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.Password.RequireLowercase = true;
            options.Password.RequiredUniqueChars = 4;
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        }).AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<IdentityDbContext>().AddDefaultTokenProviders();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true, ValidIssuer = issuer, ValidateAudience = true, ValidAudience = issuer,
                ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                ValidateLifetime = true, ClockSkew = TimeSpan.FromMinutes(1),
                RequireExpirationTime = true, RequireSignedTokens = true,
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                NameClaimType = ClaimTypes.Name, RoleClaimType = ClaimTypes.Role
            };
            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = async context =>
                {
                    var principal = context.Principal;
                    var identity = principal?.Identity as ClaimsIdentity;
                    if (principal is null || identity is null
                        || !Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
                        || !Guid.TryParse(principal.FindFirstValue(SessionIdClaimType), out var sessionId))
                    {
                        context.Fail("The token does not identify an active session.");
                        return;
                    }

                    var services = context.HttpContext.RequestServices;
                    var database = services.GetRequiredService<IdentityDbContext>();
                    var sessionOwnerId = userId;
                    var isImpersonating = principal.HasClaim(ImpersonationClaims.ReadOnly, "true");
                    if (isImpersonating)
                    {
                        if (!Guid.TryParse(principal.FindFirstValue(ImpersonationClaims.ImpersonatorId), out sessionOwnerId))
                        {
                            context.Fail("The impersonation session is invalid.");
                            return;
                        }
                    }

                    var now = DateTimeOffset.UtcNow;
                    var authorizationRows = await (
                        from user in database.Users.AsNoTracking()
                        join userRole in database.UserRoles.AsNoTracking() on user.Id equals userRole.UserId into userRoles
                        from userRole in userRoles.DefaultIfEmpty()
                        join role in database.Roles.AsNoTracking() on userRole.RoleId equals role.Id into roles
                        from role in roles.DefaultIfEmpty()
                        where user.Id == userId
                        select new
                        {
                            user.IsActive,
                            RoleName = role == null ? null : role.Name,
                            HasActiveSession = database.RefreshTokens.Any(token =>
                                token.UserId == sessionOwnerId
                                && token.SessionId == sessionId
                                && token.RevokedAt == null
                                && token.ExpiresAt > now),
                            HasAuthorizedSessionOwner = !isImpersonating || database.Users.Any(operatorUser =>
                                operatorUser.Id == sessionOwnerId
                                && operatorUser.IsActive
                                && database.UserRoles.Any(operatorRole =>
                                    operatorRole.UserId == operatorUser.Id
                                    && database.Roles.Any(role =>
                                        role.Id == operatorRole.RoleId && role.Name == "Admin")))
                        }).ToListAsync(context.HttpContext.RequestAborted);

                    var authorization = authorizationRows.FirstOrDefault();
                    if (authorization is null || !authorization.IsActive)
                    {
                        context.Fail("The account is no longer active.");
                        return;
                    }

                    if (!authorization.HasAuthorizedSessionOwner)
                    {
                        context.Fail("The impersonation operator is no longer authorized.");
                        return;
                    }

                    if (!authorization.HasActiveSession)
                    {
                        context.Fail("The session has been revoked or expired.");
                        return;
                    }

                    foreach (var roleClaim in identity.FindAll(identity.RoleClaimType).ToArray())
                        identity.RemoveClaim(roleClaim);
                    foreach (var role in authorizationRows.Select(row => row.RoleName)
                                 .Where(role => role is not null).Distinct())
                        identity.AddClaim(new Claim(identity.RoleClaimType, role));
                }
            };
        });
        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
            options.AddPolicy("BackOffice", policy => policy.RequireRole("Admin", "BackOffice"));
            // The warehouse keeper signs in to the same panel but only touches stock operations.
            options.AddPolicy("Warehouse", policy => policy.RequireRole("Admin", "BackOffice", "Warehouse"));
            options.AddPolicy("Cashier", policy => policy.RequireRole("Admin", "BackOffice", "Cashier", "Supervisor"));
            options.AddPolicy("Supervisor", policy => policy.RequireRole("Admin", "Supervisor"));
            // The address book and the customer-side checkout belong to shoppers. Staff reach the same
            // data through the back-office endpoints, so a warehouse-only account must not pass here.
            options.AddPolicy("Customer", policy => policy.RequireRole("Customer"));
            options.AddPolicy("CustomerOrBackOffice", policy => policy.RequireRole("Customer", "Admin", "BackOffice"));
            options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
        });
        services.AddScoped<ICustomerAddressReader, CustomerAddressReader>();
        return services;
    }

    internal static string GetSigningKey(IConfiguration configuration) =>
        configuration["Authentication:SigningKey"] is { Length: >= 32 } signingKey
            ? signingKey
            : throw new InvalidOperationException("Authentication:SigningKey باید از secret خارجی و حداقل ۳۲ کاراکتر تأمین شود.");
}
