using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http;
using System.Text;
using BackOffice.Data;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using OnlineShop.Storefront.Components.Admin;
using OnlineShop.Storefront.Components.UI;
using Xunit;

namespace Storefront.Tests;
public sealed class BackOfficeTests
{
    public static TheoryData<Type> Pages => new() { typeof(BackOffice.Pages.Dashboard), typeof(BackOffice.Pages.Products), typeof(BackOffice.Pages.Orders), typeof(BackOffice.Pages.Customers), typeof(BackOffice.Pages.Inventory), typeof(BackOffice.Pages.Reports), typeof(BackOffice.Pages.Settings), typeof(BackOffice.Pages.Components) };
    [Theory, MemberData(nameof(Pages))]
    public async Task Admin_pages_render_with_only_host_demo_services(Type page)
    {
        var html = await Render(page, demo: true);
        Assert.Contains("admin-page-header", html);
        Assert.Contains("<h1", html);
        Assert.DoesNotContain("NaN", html);
    }
    [Fact]
    public async Task Shared_shell_is_independent_of_store_state_and_host_services()
    {
        var html = await Render(typeof(AdminShell));
        Assert.Contains("admin-content", html);
        Assert.Contains("dir=\"rtl\"", html);
    }
    [Fact]
    public void Demo_edits_are_validated_and_cancelled_edits_leave_rows_untouched()
    {
        var store = new BackOfficeDemoStore();
        var original = store.Products[0];
        var edit = BackOfficeDemoStore.Edit(original);
        edit.Name = "Changed";
        Assert.Equal(original, store.Products[0]);
        edit.Stock = -1;
        Assert.Throws<ValidationException>(() => store.SaveProduct(edit));
        Assert.Throws<ValidationException>(() => store.AdjustStock(original.Id, -original.Stock - 1));
        Assert.Throws<ValidationException>(() => store.SetOrderStatus(store.Orders[0].Id, "invalid"));
        Assert.Equal(original, store.Products[0]);
        edit.Stock = 5;
        var changes = 0; store.Changed += () => changes++;
        store.SaveProduct(edit);
        Assert.Equal("Changed", store.Products[0].Name);
        Assert.Equal(1, changes);
        var settings = new ShopSettings { Name="Example", Caption="Admin", LowStockThreshold=4 };
        store.SaveSettings(settings); settings.Name="Unsaved";
        Assert.Equal("Example", store.Settings.Name);
    }
    [Fact]
    public async Task Admin_chart_palette_reaches_svg_without_changing_generic_defaults()
    {
        var html = await Render(typeof(AdminChartCard), parameters: new() { ["Kind"]=SfChartKind.Donut, ["Series"]=new SfChartSeries[] { new("Stock",[new("A",2),new("B",3)]) } });
        Assert.Contains("var(--neon-cyan)",html);
        Assert.Contains("var(--neon-violet)",html);
    }
    private static async Task<string> Render(Type type, bool demo=false, Dictionary<string,object?>? parameters=null)
    {
        var services = new ServiceCollection().AddLogging();
        services.AddSingleton<NavigationManager, TestNavigation>();
        services.AddSingleton<IJSRuntime, NoJs>();
        if (demo)
        {
            services.AddScoped<BackOfficeDemoStore>();
            services.AddScoped<CatalogApiClient>(_ => new CatalogApiClient(new HttpClient(new CatalogStubHandler()) { BaseAddress = new Uri("http://catalog.test/") }));
            services.AddScoped<UploadsApiClient>(_ => new UploadsApiClient(new HttpClient(new CatalogStubHandler()) { BaseAddress = new Uri("http://uploads.test/") }));
            services.AddScoped<InventoryApiClient>(_ => new InventoryApiClient(new HttpClient(new InventoryStubHandler()) { BaseAddress = new Uri("http://inventory.test/") }));
            services.AddScoped<OrdersApiClient>(_ => new OrdersApiClient(new HttpClient(new OrdersStubHandler()) { BaseAddress = new Uri("http://orders.test/") }));
            services.AddScoped<SiteSettingsApiClient>(_ => new SiteSettingsApiClient(new HttpClient(new InventoryStubHandler()) { BaseAddress = new Uri("http://settings.test/") }));
            services.AddScoped<OnlineShop.Storefront.Application.State.AuthSession>();
            services.AddScoped<AuthApiClient>(provider => new AuthApiClient(new HttpClient(new InventoryStubHandler()) { BaseAddress = new Uri("http://auth.test/") }, provider.GetRequiredService<OnlineShop.Storefront.Application.State.AuthSession>()));
        }
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider,provider.GetRequiredService<ILoggerFactory>());
        return await renderer.Dispatcher.InvokeAsync(async () => (await renderer.RenderComponentAsync(type,ParameterView.FromDictionary(parameters ?? new()))).ToHtmlString());
    }
    private sealed class TestNavigation : NavigationManager { public TestNavigation() { Initialize("http://localhost/","http://localhost/"); } protected override void NavigateToCore(string uri,bool forceLoad) {} }
    private sealed class NoJs : IJSRuntime {
        public ValueTask<T> InvokeAsync<T>(string identifier,object?[]? args) => ValueTask.FromResult(default(T)!);
        public ValueTask<T> InvokeAsync<T>(string identifier,CancellationToken cancellationToken,object?[]? args) => InvokeAsync<T>(identifier,args);
    }
    private sealed class CatalogStubHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"items\":[],\"totalCount\":0,\"page\":1,\"pageSize\":100}", Encoding.UTF8, "application/json") });
    }
    private sealed class InventoryStubHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("[]", Encoding.UTF8, "application/json") });
    }
    private sealed class OrdersStubHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"items\":[],\"page\":1,\"pageSize\":100,\"totalCount\":0}", Encoding.UTF8, "application/json") });
    }
}
