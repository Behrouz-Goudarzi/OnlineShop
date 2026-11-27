using Microsoft.AspNetCore.StaticFiles;

namespace OnlineShop.Api.Infrastructure.Security;

/// <summary>
/// Adds the browser hardening headers that apply to every API response and to uploaded media.
/// The API only returns JSON, so its CSP can be maximally restrictive.
/// </summary>
internal static class SecurityHeaders
{
    private const string ApiContentSecurityPolicy =
        "default-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";

    private const string StaticContentSecurityPolicy =
        "default-src 'none'; style-src 'unsafe-inline'; img-src 'self' data:; media-src 'self'";

    internal static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app, bool isDevelopment)
    {
        return app.Use(async (context, next) =>
        {
            var headers = context.Response.Headers;
            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            headers["Permissions-Policy"] =
                "camera=(), microphone=(), geolocation=(), payment=(), usb=(), interest-cohort=()";
            headers["Cross-Origin-Opener-Policy"] = "same-origin";
            headers["Cross-Origin-Resource-Policy"] = "same-site";
            headers["X-Permitted-Cross-Domain-Policies"] = "none";
            headers.Remove("Server");
            headers.Remove("X-Powered-By");

            if (!isDevelopment)
                headers["Content-Security-Policy"] = ApiContentSecurityPolicy;

            await next();
        });
    }

    internal static void ApplyStaticFileHeaders(StaticFileResponseContext context)
    {
        var headers = context.Context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["Content-Security-Policy"] = StaticContentSecurityPolicy;
        headers["Cross-Origin-Resource-Policy"] = "cross-origin";
        headers["Cache-Control"] = "public, max-age=86400";
    }
}
