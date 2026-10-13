using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using FluentValidation;
using OnlineShop.Services.Catalog.Features.Commands.CreateProduct;
using OnlineShop.Services.Catalog.Features.Commands.UpdateProductDetails;
using OnlineShop.Services.Catalog.Features.Commands.ChangeProductPrice;
using OnlineShop.Services.Catalog.Features.Commands.AddProductImage;
using OnlineShop.Services.Catalog.Features.Commands.SetDefaultProductImage;
using OnlineShop.Services.Catalog.Features.Commands.RemoveProductImage;
using OnlineShop.Services.Catalog.Features.Commands.AddDiscountPolicy;
using OnlineShop.Services.Catalog.Features.Commands.RemoveDiscountPolicy;
using OnlineShop.Services.Catalog.Features.Commands.PublishProduct;
using OnlineShop.Services.Catalog.Features.Commands.ArchiveProduct;
using OnlineShop.Services.Catalog.Features.Commands.AddBundleItem;
using OnlineShop.Services.Catalog.Features.Commands.ChangeDiscountTiers;
using OnlineShop.Shared.Seedwork.Web;
using OnlineShop.Services.Catalog.Persistence;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog;

public static class Registration
{
    public static IServiceCollection AddCatalogPersistence(
        this IServiceCollection services,
        Action<DbContextOptionsBuilder> configureOptions) =>
        services.AddSeedworkDbContext<CatalogDbContext>(configureOptions);

    public static IServiceCollection AddCatalogFeatures(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(Registration).Assembly, includeInternalTypes: true);
        services.AddCatalogExceptionHandling();
        return services;
    }

    public static IServiceCollection AddCatalogExceptionHandling(this IServiceCollection services) =>
        services.AddSeedworkExceptionHandling();

    public static IEndpointRouteBuilder MapCatalogCommands(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapCreateProductEndpoint();
        endpoints.MapUpdateProductDetailsEndpoint();
        endpoints.MapChangeProductPriceEndpoint();
        endpoints.MapAddProductImageEndpoint();
        endpoints.MapSetDefaultProductImageEndpoint();
        endpoints.MapRemoveProductImageEndpoint();
        endpoints.MapAddDiscountPolicyEndpoint();
        endpoints.MapRemoveDiscountPolicyEndpoint();
        endpoints.MapPublishProductEndpoint();
        endpoints.MapArchiveProductEndpoint();
        endpoints.MapAddBundleItemEndpoint();
        endpoints.MapChangeDiscountTiersEndpoint();
        return endpoints;
    }
}
