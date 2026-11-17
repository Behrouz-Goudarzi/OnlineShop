using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using OnlineShop.Storefront.Components.UI;
using OnlineShop.Storefront.Components.Store.Categories;
using OnlineShop.Storefront.Models;
using Xunit;

namespace Storefront.Tests;

public sealed class UiComponentTests
{
    [Theory]
    [InlineData(SfChartKind.Bar)] [InlineData(SfChartKind.Donut)]
    [InlineData(SfChartKind.HeatMap)] [InlineData(SfChartKind.Line)]
    [InlineData(SfChartKind.Pie)] [InlineData(SfChartKind.Radar)]
    [InlineData(SfChartKind.Rose)] [InlineData(SfChartKind.Scatter)]
    [InlineData(SfChartKind.StackedBar)] [InlineData(SfChartKind.TimeSeries)]
    public async Task Charts_render_accessible_data_without_backend_services_and_with_invariant_coordinates(SfChartKind kind)
    {
        var old = CultureInfo.CurrentCulture;
        try {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            var html = await Html<SfChart>(new() {
                ["Title"] = "Revenue", ["Kind"] = kind,
                ["Series"] = new SfChartSeries[] {
                    new("Current", [new("A", -4.5, -2), new("B", 8.25, 4), new("C", 12, 7), new("Invalid", double.NaN)]),
                    new("Previous", [new("A", 3.5), new("B", 0), new("C", 6)])
                }
            });
            Assert.Contains("role=\"img\"", html);
            Assert.Contains("<caption>Revenue</caption>", html);
            Assert.Contains("Current", html);
            Assert.Contains("8.25", html);
            Assert.DoesNotContain("NaN", html);
            Assert.DoesNotContain("Infinity", html);
            Assert.DoesNotContain("Invalid", html);
        } finally { CultureInfo.CurrentCulture = old; }
    }

    [Theory]
    [InlineData(SfChartKind.Bar)] [InlineData(SfChartKind.Pie)] [InlineData(SfChartKind.Sankey)]
    public async Task Empty_charts_have_a_readable_empty_state(SfChartKind kind) =>
        Assert.Contains("No data", await Html<SfChart>(new() { ["Kind"] = kind }));

    [Fact]
    public async Task Sankey_handles_acyclic_flow_and_rejects_cycles()
    {
        var valid = await Html<SfSankeyChart>(new() { ["Links"] = new SfSankeyLink[] { new("A", "B", 10), new("A", "C", 5), new("B", "C", 4) } });
        Assert.Contains("stroke-width=", valid);
        Assert.DoesNotContain("acyclic links", valid);
        var cyclic = await Html<SfSankeyChart>(new() { ["Links"] = new SfSankeyLink[] { new("A", "B", 10), new("B", "A", 5) } });
        Assert.Contains("acyclic links", cyclic);
        Assert.DoesNotContain("NaN", cyclic);
    }

    [Fact]
    public void Numeric_domain_and_full_circle_geometry_handle_degenerate_data()
    {
        var zero = SfChartGeometry.Range([0, 0], true);
        Assert.True(zero.Max > zero.Min);
        Assert.Equal(50, SfChartGeometry.Scale(0, zero, 0, 100));
        var negative = SfChartGeometry.Range([-8, -2], true);
        Assert.Equal(0, negative.Max);
        Assert.Equal(-8, negative.Min);
        var circle = SfChartGeometry.Sector(100, 100, 80, 0, Math.Tau, 50);
        Assert.Contains(" A80,80", circle);
        Assert.Contains(" A50,50", circle);
        Assert.DoesNotContain("NaN", circle);
    }

    private record Row(string Name, int Price);

    [Fact]
    public async Task Grid_sorts_numbers_pages_and_filters_then_reports_selection()
    {
        using var services = Services();
        await using var renderer = new InteractiveRenderer(services);
        Row? selected = null;
        await renderer.Mount<SfDataGrid<Row>>(new() {
            ["Items"] = new Row[] { new("Apricot", 20), new("Berry", 3), new("Cherry", 100) },
            ["Columns"] = new SfColumn<Row>[] { new("Name", x => x.Name), new("Price", x => x.Price) },
            ["PageSize"] = 2, ["Selectable"] = true,
            ["SelectedChanged"] = EventCallback.Factory.Create<Row>(this, r => selected = r)
        });
        Assert.Contains("Apricot", renderer.Text);
        Assert.DoesNotContain("Cherry", renderer.Text);
        // Root grid's two click handlers are column sorting actions.
        await renderer.Fire("onclick", new MouseEventArgs(), 1, rootOnly: true);
        Assert.True(renderer.Text.IndexOf("Berry", StringComparison.Ordinal) < renderer.Text.IndexOf("Apricot", StringComparison.Ordinal));
        await renderer.Fire("oninput", new ChangeEventArgs { Value = "CHERRY" }, rootOnly: true);
        Assert.Contains("Cherry", renderer.Text);
        Assert.DoesNotContain("Apricot", renderer.Text);
        await renderer.Fire("onclick", new MouseEventArgs(), 2, rootOnly: true);
        Assert.Equal("Cherry", selected?.Name);
        await renderer.Fire("oninput", new ChangeEventArgs { Value = "missing" }, rootOnly: true);
        Assert.Contains("No matching rows", renderer.Text);
        await renderer.Fire("oninput", new ChangeEventArgs { Value = "" }, rootOnly: true);
        // The last descendant click handler is the Next pagination button.
        await renderer.FireLast("onclick", new MouseEventArgs());
        Assert.Contains("Cherry", renderer.Text);
        Assert.DoesNotContain("Berry", renderer.Text);
    }

    [Fact]
    public async Task Form_validates_annotations_before_invoking_valid_submit()
    {
        using var services = Services();
        await using var renderer = new InteractiveRenderer(services);
        var model = new RequiredModel();
        var valid = 0; var invalid = 0;
        await renderer.Mount<SfForm>(new() {
            ["Model"] = model,
            ["OnValidSubmit"] = EventCallback.Factory.Create<Microsoft.AspNetCore.Components.Forms.EditContext>(this, _ => valid++),
            ["OnInvalidSubmit"] = EventCallback.Factory.Create<Microsoft.AspNetCore.Components.Forms.EditContext>(this, _ => invalid++)
        });
        await renderer.Fire("onsubmit", EventArgs.Empty);
        Assert.Equal(0, valid); Assert.Equal(1, invalid);
        Assert.Contains("Name is required", renderer.Text);
        model.Name = "Valid";
        await renderer.Fire("onsubmit", EventArgs.Empty);
        Assert.Equal(1, valid); Assert.Equal(1, invalid);
    }

    [Fact]
    public async Task Chip_set_preserves_multi_selection_and_single_mode_replaces_it()
    {
        using var services = Services();
        await using var renderer = new InteractiveRenderer(services);
        IReadOnlyList<string> selection = [];
        await renderer.Mount<SfChipSet>(new() {
            ["Options"] = new SfOption[] { new("a", "A"), new("b", "B") },
            ["Value"] = new string[] { "a" },
            ["Multiple"] = false,
            ["ValueChanged"] = EventCallback.Factory.Create<IReadOnlyList<string>>(this, v => selection = v)
        });
        await renderer.Fire("onclick", new MouseEventArgs(), 1);
        Assert.Equal(new[] { "b" }, selection);
    }

    [Fact]
    public async Task Content_is_encoded_and_element_rejects_executable_tags()
    {
        var html = await Html<SfHighlighter>(new() { ["Value"] = "<script>alert(1)</script>", ["Search"] = "alert" });
        Assert.DoesNotContain("<script>", html);
        Assert.Contains("<mark>alert</mark>", html);
        await Assert.ThrowsAsync<ArgumentException>(() => Html<SfElement>(new() { ["Tag"] = "script" }));
    }

    private sealed class RequiredModel { [Required(ErrorMessage = "Name is required")] public string? Name { get; set; } }
    [Fact]
    public async Task Gallery_renders_all_families_without_backend_registration()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IJSRuntime, NoJs>();
        services.AddSingleton<NavigationManager, GalleryNavigation>();
        services.AddSingleton<OnlineShop.Storefront.Application.State.UserPreferencesService>();
        services.AddSingleton<OnlineShop.Storefront.Application.Localization.StorefrontText>();
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        var html = await renderer.Dispatcher.InvokeAsync(async () => (await renderer.RenderComponentAsync<WebApp.Pages.ComponentsGallery>()).ToHtmlString());
        Assert.Contains("sf-data-grid", html);
        Assert.Contains("sf-split-panel", html);
        Assert.Contains("Sankey Chart", html);
        Assert.Contains("sf-dialog", html);
        Assert.DoesNotContain("NaN", html);
    }
    private sealed class GalleryNavigation : NavigationManager {
        public GalleryNavigation() { Initialize("http://localhost/", "http://localhost/components"); }
        protected override void NavigateToCore(string uri, bool forceLoad) { }
    }
    [Fact]
    public void Legume_icon_package_resolves_to_real_paths()
    {
        string[] keys = ["lentil", "chickpea", "mung-bean", "kidney-bean", "split-pea", "soybean", "peanut", "bean-pod"];
        foreach (var key in keys)
        {
            Assert.Contains(SfIconCatalog.Items, item => item.Key == key && item.Group == "Legumes");
            Assert.NotEqual(SfIconCatalog.GetPath("check"), SfIconCatalog.GetPath(key));
        }
        Assert.Equal(keys, SfIconCatalog.Items.Where(item => item.Group == "Legumes").Select(item => item.Key).ToArray());
    }

    [Fact]
    public async Task Icon_picker_shows_the_selected_icon_and_its_name()
    {
        var html = await Html<SfIconPicker>(new() { ["Label"] = "Icon", ["Value"] = "chickpea" });
        var text = System.Net.WebUtility.HtmlDecode(html);
        Assert.Contains("نخود", text);
        Assert.Contains(SfIconCatalog.GetPath("chickpea"), text);
        Assert.Contains("aria-haspopup=\"listbox\"", text);
        Assert.Contains("aria-expanded=\"false\"", text);
    }

    [Fact]
    public async Task Icon_picker_keeps_an_unknown_stored_key_visible()
    {
        var html = await Html<SfIconPicker>(new() { ["Value"] = "legacy-key" });
        Assert.Contains("legacy-key", html);
        Assert.Contains(SfIconCatalog.GetPath("check"), html);
    }

    [Fact]
    public async Task Image_uploader_shows_the_stored_url_preview_and_alt_field()
    {
        var html = await Html<SfImageUploader>(new()
        {
            ["Value"] = "https://shop.example.com/Uploads/abc.png",
            ["Alt"] = "عدس سبز"
        });
        var text = System.Net.WebUtility.HtmlDecode(html);
        Assert.Contains("sf-image-uploader", text);
        Assert.Contains("https://shop.example.com/Uploads/abc.png", text);
        Assert.Contains("readonly", text);
        Assert.Contains("عدس سبز", text);
        Assert.Contains("sf-drop-zone", text);
        Assert.Contains("data-state=\"idle\"", text);
    }

    [Fact]
    public async Task Image_uploader_without_a_value_renders_only_the_drop_zone()
    {
        var html = await Html<SfImageUploader>(new() { ["Label"] = "upload" });
        Assert.Contains("sf-drop-zone", html);
        Assert.DoesNotContain("sf-image-uploader__preview", html);
    }

    [Theory]
    [InlineData("product", "۱۲۰۰×۱۲۰۰")]
    [InlineData("category", "۸۰۰×۸۰۰")]
    [InlineData("catalog", "۳۲۰×۲۶۰")]
    public async Task Image_hints_state_the_recommended_dimensions(string kind, string dimensions)
    {
        var text = System.Net.WebUtility.HtmlDecode(await Html<SfImageHints>(new() { ["Kind"] = kind }));
        Assert.Contains("sf-image-hints", text);
        Assert.Contains(dimensions, text);
    }

    [Fact]
    public async Task Category_card_uses_the_stored_icon_and_falls_back_to_grid()
    {
        var stored = await Html<CategoryCard>(new() { ["Category"] = new Category("c1", "Legumes", "lentil") });
        Assert.Contains(SfIconCatalog.GetPath("lentil"), stored);
        var fallback = await Html<CategoryCard>(new() { ["Category"] = new Category("c2", "Legacy", "") });
        Assert.Contains(SfIconCatalog.GetPath("grid"), fallback);
    }

    private static ServiceProvider Services()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IJSRuntime, NoJs>();
        return services.BuildServiceProvider();
    }
    private sealed class NoJs : IJSRuntime {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => ValueTask.FromResult(default(TValue)!);
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => InvokeAsync<TValue>(identifier, args);
    }
    private static async Task<string> Html<T>(Dictionary<string, object?> parameters) where T : IComponent
    {
        await using var services = Services();
        await using var renderer = new HtmlRenderer(services, services.GetRequiredService<ILoggerFactory>());
        return await renderer.Dispatcher.InvokeAsync(async () => (await renderer.RenderComponentAsync<T>(ParameterView.FromDictionary(parameters!))).ToHtmlString());
    }

    // Interactive test renderer dispatches actual Blazor handlers, without a third-party test dependency.
#pragma warning disable BL0006
    private sealed class InteractiveRenderer(IServiceProvider services) : Renderer(services, services.GetRequiredService<ILoggerFactory>())
    {
        private int root;
        public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();
        protected override Task UpdateDisplayAsync(in RenderBatch renderBatch) => Task.CompletedTask;
        protected override void HandleException(Exception exception) => throw exception;
        public Task Mount<T>(Dictionary<string, object?> parameters) where T : IComponent => Dispatcher.InvokeAsync(async () => {
            root = AssignRootComponentId(InstantiateComponent(typeof(T)));
            await RenderRootComponentAsync(root, ParameterView.FromDictionary(parameters!));
        });
        private IEnumerable<RenderTreeFrame> Frames(int component, bool nested) {
            var frames = GetCurrentRenderTreeFrames(component);
            for (var i = 0; i < frames.Count; i++) {
                var f = frames.Array[i]; yield return f;
                if (nested && f.FrameType == RenderTreeFrameType.Component)
                    foreach (var child in Frames(f.ComponentId, true)) yield return child;
            }
        }
        public string Text => string.Join(" ", Frames(root, true).Where(f => f.FrameType is RenderTreeFrameType.Text or RenderTreeFrameType.Markup).Select(f => f.FrameType == RenderTreeFrameType.Text ? f.TextContent : f.MarkupContent));
        public Task Fire(string name, EventArgs args, int index = 0, bool rootOnly = false) => Dispatcher.InvokeAsync(() => DispatchEventAsync(
            Frames(root, !rootOnly).Where(f => f.FrameType == RenderTreeFrameType.Attribute && f.AttributeName == name && f.AttributeEventHandlerId != 0).ElementAt(index).AttributeEventHandlerId, null, args));
        public Task FireLast(string name, EventArgs args) => Dispatcher.InvokeAsync(() => DispatchEventAsync(
            Frames(root, true).Last(f => f.FrameType == RenderTreeFrameType.Attribute && f.AttributeName == name && f.AttributeEventHandlerId != 0).AttributeEventHandlerId, null, args));
    }
#pragma warning restore BL0006
}
