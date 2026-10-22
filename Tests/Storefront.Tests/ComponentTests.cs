using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OnlineShop.Storefront;
using OnlineShop.Storefront.Application.Interfaces;
using OnlineShop.Storefront.Components.Store.Products;
using OnlineShop.Storefront.Infrastructure.Api;
using OnlineShop.Storefront.Models;
using Xunit;
using WebApp;
using WebApp.Infrastructure.Demo;

namespace Storefront.Tests;

public sealed class ComponentTests
{
    [Theory]
    [InlineData("success", "Perfectly ripe avocados")]
    [InlineData("empty", "محصولی پیدا نشد")]
    [InlineData("error", "Test store offline")]
    public async Task Product_grid_renders_success_empty_and_failure(string mode, string expected)
    {
        var services = Services();
        services.AddScoped<IProductApiClient>(_ => new ProductStub(mode));
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var result = await renderer.RenderComponentAsync<ProductGrid>();
            return result.ToHtmlString();
        });
        Assert.Contains(mode == "error" ? "role=\"alert\"" : mode == "empty" ? "role=\"status\"" : expected, html);
        if (mode == "error") Assert.Contains("error-state", html);
    }

    [Fact]
    public async Task Product_grid_renders_loading_before_data_completes()
    {
        var completion = new TaskCompletionSource<ProductPage>(TaskCreationOptions.RunContinuationsAsynchronously);
        var services = Services();
        services.AddScoped<IProductApiClient>(_ => new PendingProducts(completion.Task));
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var result = renderer.BeginRenderingComponent<ProductGrid>();
            Assert.Contains("Loading, please wait", result.ToHtmlString());
            completion.SetResult(new([], 0));
            await result.QuiescenceTask;
            Assert.Contains("empty-state", result.ToHtmlString());
        });
    }

    [Fact]
    public void Live_mode_requires_an_explicit_api_url()
    {
        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddStorefront(new ConfigurationBuilder().Build()));
    }

    private static ServiceCollection Services()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddWebApp(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["BackendApi:UseDemoApi"] = "true" }).Build());
        return services;
    }
    private sealed class ProductStub(string mode) : IProductApiClient
    {
        public Task<ProductPage> GetProductsAsync(ProductQuery query, CancellationToken cancellationToken = default) => mode switch
        {
            "success" => new DemoStoreApiClient().GetProductsAsync(new(Search: "avocado"), cancellationToken),
            "empty" => Task.FromResult(new ProductPage([], 0)),
            _ => Task.FromException<ProductPage>(new ApiException("Test store offline"))
        };
        public Task<Product> GetProductAsync(string id, CancellationToken cancellationToken = default) => new DemoStoreApiClient().GetProductAsync(id, cancellationToken);
    }
    private sealed class PendingProducts(Task<ProductPage> task) : IProductApiClient
    {
        public Task<ProductPage> GetProductsAsync(ProductQuery query, CancellationToken cancellationToken = default) => task.WaitAsync(cancellationToken);
        public Task<Product> GetProductAsync(string id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
