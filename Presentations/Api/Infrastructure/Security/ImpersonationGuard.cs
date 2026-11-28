using OnlineShop.Services.Identity.Features.Auth;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Api.Infrastructure.Security;

/// <summary>
/// §12: an impersonation token is read-only. The marker lives in the signed token, and this guard
/// refuses every mutating request made with such a token so an administrator looking at an account
/// "as the customer sees it" can never change the customer's data by accident.
/// </summary>
internal sealed class ImpersonationGuard(RequestDelegate next)
{
    private static readonly HashSet<string> MutatingMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        HttpMethods.Post, HttpMethods.Put, HttpMethods.Patch, HttpMethods.Delete
    };

    public async Task InvokeAsync(HttpContext context)
    {
        if (IsReadOnlyImpersonation(context.User) &&
            MutatingMethods.Contains(context.Request.Method) &&
            context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new
            {
                type = "https://tools.ietf.org/html/rfc9110#section-15.5.4",
                title = "نشست جانشینی فقط خواندنی است",
                status = StatusCodes.Status403Forbidden,
                detail = "در حالت مشاهده به‌جای کاربر، امکان تغییر داده وجود ندارد.",
                code = ErrorCodes.AuthImpersonationReadOnly
            });
            return;
        }

        await next(context);
    }

    private static bool IsReadOnlyImpersonation(System.Security.Claims.ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true &&
        string.Equals(user.FindFirst(ImpersonationClaims.ReadOnly)?.Value, "true", StringComparison.OrdinalIgnoreCase);
}
