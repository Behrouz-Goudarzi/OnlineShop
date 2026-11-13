using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WebApp;
using WebApp.Infrastructure;
using Xunit;

namespace Storefront.Tests;

public sealed class AboutPageTests
{
    [Fact]
    public async Task About_renders_sections_in_api_order()
    {
        var sections = new ContentPlacementResponse(
        [
            Page("تاریخچه", "about-history"),
            Page("ویژگی‌ها", "about-features")
        ], 2, 1, 20);

        var html = await RenderAsync(SettingsHandler(), JsonHandler(Json(sections)));

        Assert.Contains("درباره ما", html);
        Assert.Contains("تاریخچه", html);
        Assert.Contains("ویژگی‌ها", html);
        Assert.True(html.IndexOf("تاریخچه", StringComparison.Ordinal) < html.IndexOf("ویژگی‌ها", StringComparison.Ordinal));
    }

    [Fact]
    public async Task About_renders_fallback_when_no_sections()
    {
        var html = await RenderAsync(SettingsHandler(), JsonHandler(Json(new ContentPlacementResponse([], 0, 1, 20))));

        Assert.Contains("about-fallback", html);
        Assert.Contains("داستان این فروشگاه در حال نوشته‌شدن است.", html);
        Assert.DoesNotContain("Page not found", html);
    }

    [Fact]
    public async Task About_renders_fallback_when_placement_call_fails()
    {
        var html = await RenderAsync(SettingsHandler(), new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError)));

        Assert.Contains("about-fallback", html);
    }

    private static async Task<string> RenderAsync(StubHandler settings, StubHandler content)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddWebApp(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["BackendApi:UseDemoApi"] = "true" }).Build());
        services.AddScoped(_ => new SiteSettingsApiClient(new HttpClient(settings) { BaseAddress = new Uri("https://test/") }));
        services.AddScoped(_ => new ContentPageApiClient(new HttpClient(content) { BaseAddress = new Uri("https://test/") }));

        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var result = await renderer.RenderComponentAsync<WebApp.Pages.About>();
            return WebUtility.HtmlDecode(result.ToHtmlString());
        });
    }

    private static StubHandler SettingsHandler() => JsonHandler(Json(new { siteName = "فروشگاه سبز", siteDescription = "تازه و ساده" }));

    private static StubHandler JsonHandler(string json) => new(_ => new HttpResponseMessage(HttpStatusCode.OK)
    {
        Content = new StringContent(json, Encoding.UTF8, "application/json")
    });

    private static ContentPageModel Page(string title, string slug) => new(
        Guid.NewGuid(), title, slug, 1, "<p>متن</p>", null, null, null, null, 2, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, 4, null, false, 0);

    private static string Json<T>(T value) => JsonSerializer.Serialize(value);

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(respond(request));
    }
}
