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
using OnlineShop.Services.Catalog.Features.Commands;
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
        services.AddValidatorsFromAssembly(typeof(Registration).Assembly);
        services.AddScoped<CreateProductHandler>();
        services.AddScoped<UpdateProductDetailsHandler>();
        services.AddScoped<ChangeProductPriceHandler>();
        services.AddScoped<AddProductImageHandler>();
        services.AddScoped<SetDefaultProductImageHandler>();
        services.AddScoped<RemoveProductImageHandler>();
        services.AddScoped<AddDiscountPolicyHandler>();
        services.AddScoped<RemoveDiscountPolicyHandler>();
        services.AddScoped<PublishProductHandler>();
        services.AddScoped<ArchiveProductHandler>();
        services.AddScoped<AddBundleItemHandler>();
        services.AddScoped<ChangeDiscountTiersHandler>();
        return services;
    }

    public static IEndpointRouteBuilder MapCatalogCommands(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapProductCommandEndpoints();
        return endpoints;
    }
}
