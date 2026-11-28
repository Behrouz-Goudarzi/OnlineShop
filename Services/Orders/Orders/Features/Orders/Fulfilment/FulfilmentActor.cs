using System.Security.Claims;

namespace OnlineShop.Services.Orders.Features.Orders.Fulfilment;

/// <summary>
/// Who performed a fulfilment action. The timeline stores a stable value: the user id when the
/// caller is a signed-in person, otherwise <c>system</c> for a background job.
/// </summary>
internal static class FulfilmentActor
{
    internal static string Resolve(ClaimsPrincipal principal)
    {
        var id = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrWhiteSpace(id)) return id;
        var name = principal.Identity?.Name;
        return string.IsNullOrWhiteSpace(name) ? "system" : name;
    }
}
