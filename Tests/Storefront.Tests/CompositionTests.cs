using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Storefront;
using OnlineShop.Storefront.Application.Interfaces;
using WebApp;
using Xunit;
namespace Storefront.Tests;
public sealed class CompositionTests
{
    [Fact]
    public void Framework_contains_no_host_routes_demo_data_or_host_references()
    {
        var assembly = typeof(StorefrontOptions).Assembly;
        Assert.DoesNotContain(assembly.GetTypes(), t => t.GetCustomAttributes(typeof(RouteAttribute),true).Length > 0 || t.Name == "DemoStoreApiClient");
        Assert.DoesNotContain(assembly.GetReferencedAssemblies(), a => a.Name is "WebApp" or "BackOffice");
    }
    [Fact]
    public void Demo_composition_is_host_owned_and_shared_across_api_interfaces()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> { ["BackendApi:UseDemoApi"]="true" }).Build();
        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddStorefront(configuration));
        using var provider = new ServiceCollection().AddWebApp(configuration).BuildServiceProvider();
        using var scope = provider.CreateScope();
        Assert.Same(scope.ServiceProvider.GetRequiredService<IProductApiClient>(),scope.ServiceProvider.GetRequiredService<ICartApiClient>());
    }
}
