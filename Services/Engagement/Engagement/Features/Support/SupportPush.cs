using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OnlineShop.Services.Engagement.Domain;
using OnlineShop.Services.Engagement.Persistence;
using WebPush;

namespace OnlineShop.Services.Engagement.Features.Support;

internal static class SupportPush
{
    internal static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/push/key", (HttpContext context, IConfiguration configuration) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var vapid = Credentials(configuration);
            return vapid is null ? Results.StatusCode(503) : Results.Ok(new { publicKey = vapid.PublicKey });
        });

        group.MapPut("/push", async (ClaimsPrincipal user, DeviceRequest request, IEngagementDbContext db, CancellationToken ct) =>
        {
            if (!Allowed(request.Endpoint)) return Results.BadRequest();
            var id = DeviceId(request.Endpoint);
            var owner = Owner(user);
            var existing = await db.Query<SupportPushDevice>().SingleOrDefaultAsync(item => item.Id == id, ct);
            if (existing is not null) return existing.OwnerId == owner ? Results.NoContent() : Results.Conflict();
            db.Set<SupportPushDevice>().Add(new SupportPushDevice(id, owner, request.Endpoint));
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequireRateLimiting("public-write");

        group.MapPost("/push/remove", async (ClaimsPrincipal user, DeviceRequest request, IEngagementDbContext db, CancellationToken ct) =>
        {
            if (!Allowed(request.Endpoint)) return Results.BadRequest();
            var id = DeviceId(request.Endpoint);
            var owner = Owner(user);
            await db.Set<SupportPushDevice>().Where(item => item.Id == id && item.OwnerId == owner).ExecuteDeleteAsync(ct);
            return Results.NoContent();
        });
    }

    internal static async Task NotifyAsync(IEngagementDbContext db, IConfiguration configuration, ILoggerFactory loggers)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(4));
        var ct = timeout.Token;
        try
        {
            var credentials = Credentials(configuration);
            if (credentials is null) return;
            var devices = await db.Query<SupportPushDevice>().ToListAsync(ct);
            using var transport = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false });
            using var client = new WebPushClient(transport);
            var expired = new System.Collections.Concurrent.ConcurrentBag<string>();
            await Parallel.ForEachAsync(devices, new ParallelOptions { CancellationToken = ct, MaxDegreeOfParallelism = 8 }, async (device, token) =>
            {
                if (!Allowed(device.Endpoint)) return;
                try
                {
                    await client.SendNotificationAsync(new PushSubscription(device.Endpoint, null, null), null,
                        new Dictionary<string, object> { ["vapidDetails"] = credentials, ["TTL"] = 300 }, token);
                }
                catch (WebPushException exception) when (exception.StatusCode is HttpStatusCode.Gone or HttpStatusCode.NotFound)
                {
                    expired.Add(device.Id);
                }
                catch (Exception) when (!token.IsCancellationRequested)
                {
                    loggers.CreateLogger(typeof(SupportPush)).LogWarning("Support push delivery failed.");
                }
            });
            if (!expired.IsEmpty)
                await db.Set<SupportPushDevice>().Where(item => expired.ToArray().Contains(item.Id)).ExecuteDeleteAsync(ct);
        }
        catch (Exception)
        {
            loggers.CreateLogger(typeof(SupportPush)).LogWarning("Support push dispatch did not complete.");
        }
    }

    private static VapidDetails? Credentials(IConfiguration config)
    {
        var subject = config["SupportPush:Subject"];
        var publicKey = config["SupportPush:PublicKey"];
        var privateKey = config["SupportPush:PrivateKey"];
        return string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(publicKey) || string.IsNullOrWhiteSpace(privateKey)
            ? null : new VapidDetails(subject, publicKey, privateKey);
    }

    private static bool Allowed(string? endpoint) =>
        endpoint is { Length: > 0 and <= 2048 } && Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) &&
        uri.Scheme == "https" && uri.IsDefaultPort && uri.UserInfo.Length == 0 && uri.Fragment.Length == 0 &&
        (uri.Host is "fcm.googleapis.com" or "updates.push.services.mozilla.com" or "web.push.apple.com" ||
         uri.Host.EndsWith(".notify.windows.com", StringComparison.Ordinal));

    private static string DeviceId(string endpoint) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(endpoint)));
    private static Guid Owner(ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException());
    private sealed record DeviceRequest(string Endpoint);
}
