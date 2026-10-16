using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using OnlineShop.Services.Identity.Domain;
using OnlineShop.Services.Identity.Persistence;
using System.Text;

namespace OnlineShop.Services.Identity;

public static class IdentityRegistration
{
    public static IServiceCollection AddIdentityService(this IServiceCollection services, IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString("Identity") ?? throw new InvalidOperationException("ConnectionStrings:Identity تنظیم نشده است.");
        var signingKey = configuration["Authentication:SigningKey"] ?? throw new InvalidOperationException("Authentication:SigningKey تنظیم نشده است.");
        var issuer = configuration["Authentication:Issuer"] ?? "OnlineShop.Api";
        services.AddDbContext<IdentityDbContext>(options => options.UseSqlServer(connection));
        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
        }).AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<IdentityDbContext>().AddDefaultTokenProviders();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true, ValidIssuer = issuer, ValidateAudience = true, ValidAudience = issuer,
                ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                ValidateLifetime = true, ClockSkew = TimeSpan.FromMinutes(1)
            };
        });
        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
            options.AddPolicy("BackOffice", policy => policy.RequireRole("Admin", "BackOffice"));
            options.AddPolicy("Customer", policy => policy.RequireAuthenticatedUser());
        });
        return services;
    }
}
