using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Builder;
using FluentValidation;
using OnlineShop.Services.Catalog.Features.Products.Commands.CreateProduct;
using OnlineShop.Services.Catalog.Features.Products.Commands.UpdateProductDetails;
using OnlineShop.Services.Catalog.Features.Products.Commands.UpdateProductAdmin;
using OnlineShop.Services.Catalog.Features.Products.Commands.ChangeProductPrice;
using OnlineShop.Services.Catalog.Features.Products.Commands.ChangeWeightQuantityPolicy;
using OnlineShop.Services.Catalog.Features.Products.Commands.ChangeProductCategory;
using OnlineShop.Services.Catalog.Features.Products.Commands.AddProductImage;
using OnlineShop.Services.Catalog.Features.Products.Commands.SetDefaultProductImage;
using OnlineShop.Services.Catalog.Features.Products.Commands.RemoveProductImage;
using OnlineShop.Services.Catalog.Features.Products.Commands.AddDiscountPolicy;
using OnlineShop.Services.Catalog.Features.Products.Commands.RemoveDiscountPolicy;
using OnlineShop.Services.Catalog.Features.Products.Commands.PublishProduct;
using OnlineShop.Services.Catalog.Features.Products.Commands.ArchiveProduct;
using OnlineShop.Services.Catalog.Features.Products.Commands.AddBundleItem;
using OnlineShop.Services.Catalog.Features.Products.Commands.ChangeDiscountTiers;
using OnlineShop.Services.Catalog.Features.Categories.Commands.CreateCategory;
using OnlineShop.Services.Catalog.Features.Categories.Commands.UpdateCategory;
using OnlineShop.Services.Catalog.Features.Products.Commands.ReplaceProductTags;
using OnlineShop.Services.Catalog.Features.Products.Commands.AddRelatedProduct;
using OnlineShop.Services.Catalog.Features.Products.Commands.RemoveRelatedProduct;
using OnlineShop.Services.Catalog.Features.Products.Queries.GetProducts;
using OnlineShop.Services.Catalog.Features.Products.Queries.GetProduct;
using OnlineShop.Services.Catalog.Features.Categories.Queries.GetCategories;
using OnlineShop.Services.Catalog.Features.Products.Commands.SetProductSeo;
using OnlineShop.Services.Catalog.Features.Products.Commands.ManageProductBarcode;
using OnlineShop.Services.Catalog.Features.Products.Queries.FindProductByBarcode;
using OnlineShop.Services.Catalog.Features.Seo.Queries.GetSitemap;
using OnlineShop.Services.Catalog.Features.Seo.Queries.ResolveProductSlug;
using OnlineShop.Shared.Contracts;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.Enumerations;

namespace OnlineShop.Services.Catalog;

public static class Registration
{
    public static IServiceCollection AddCatalogPersistence(
        this IServiceCollection services,
        Action<DbContextOptionsBuilder> configureOptions)
    {
        services.AddDbContext<CatalogDbContext>(configureOptions);
        services.AddScoped<ICatalogDbContext>(provider => provider.GetRequiredService<CatalogDbContext>());
        return services;
    }

    public static IServiceCollection AddCatalogFeatures(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(Registration).Assembly, includeInternalTypes: true);
        services.AddScoped<IProductSnapshotReader, CatalogProductSnapshotReader>();
        // §10: the public origin the sitemap advertises and the page size it uses.
        services.AddOptions<Catalog.Features.Seo.SeoOptions>().BindConfiguration(Catalog.Features.Seo.SeoOptions.SectionName);
        return services;
    }

    public static IEndpointRouteBuilder MapCatalogCommands(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("").RequireAuthorization("BackOffice");
        admin.MapCreateProductEndpoint();
        admin.MapUpdateProductDetailsEndpoint();
        admin.MapUpdateProductAdminEndpoint();
        admin.MapChangeProductPriceEndpoint();
        admin.MapChangeWeightQuantityPolicyEndpoint();
        admin.MapChangeProductCategoryEndpoint();
        admin.MapAddProductImageEndpoint();
        admin.MapSetDefaultProductImageEndpoint();
        admin.MapRemoveProductImageEndpoint();
        admin.MapAddDiscountPolicyEndpoint();
        admin.MapRemoveDiscountPolicyEndpoint();
        admin.MapPublishProductEndpoint();
        admin.MapArchiveProductEndpoint();
        admin.MapAddBundleItemEndpoint();
        admin.MapChangeDiscountTiersEndpoint();
        admin.MapCreateCategoryEndpoint();
        admin.MapUpdateCategoryEndpoint();
        admin.MapReplaceProductTagsEndpoint();
        admin.MapAddRelatedProductEndpoint();
        admin.MapRemoveRelatedProductEndpoint();
        admin.MapSetProductSeoEndpoint();
        admin.MapManageProductBarcodeEndpoint();
        return endpoints;
    }

    public static IEndpointRouteBuilder MapCatalogQueries(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGetProductsEndpoint();
        endpoints.MapFindProductByBarcodeEndpoint();
        endpoints.MapGetProductEndpoint();
        endpoints.MapGetCategoriesEndpoint();
        endpoints.MapResolveProductSlugEndpoint();
        endpoints.MapGetSitemapEndpoint();
        return endpoints;
    }
}

internal sealed class CatalogProductSnapshotReader(ICatalogDbContext db) : IProductSnapshotReader
{
    public async Task<CatalogProductSnapshot?> GetAsync(Guid productId, CancellationToken cancellationToken = default) =>
        (await GetManyAsync([productId], cancellationToken)).FirstOrDefault();

    public async Task<IReadOnlyList<CatalogProductSnapshot>> GetManyAsync(IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken = default)
    {
        if (productIds.Count == 0) return [];
        var ids = productIds.Distinct().Select(id => new Domain.Products.StronglyTypeds.ProductId(id)).ToArray();
        var rows = await db.Query<Product>().Where(x => ids.Contains(x.Id) && x.Status == ProductStatus.Published).Select(x => new
        {
            ProductId = x.Id, x.Name, UnitPrice = x.PricingPolicy.PricePerUnit,
            Minimum = x.PricingPolicy.MinimumOrderQuantity, Increment = x.PricingPolicy.OrderIncrement,
            Maximum = x.SalesUnit == SalesUnit.Gram ? 100000m : 9999m, IsByWeight = x.SalesUnit == SalesUnit.Gram,
            NonReturnable = x.NonReturnable,
            Tiers = x.PricingPolicy.DiscountTiers.Select(tier => new CatalogQuantityDiscountTier(tier.MinimumQuantity, tier.Percentage)).ToArray()
        }).ToListAsync(cancellationToken);
        return rows.Select(product => new CatalogProductSnapshot(product.ProductId.Value, product.Name, product.UnitPrice,
            product.Minimum, product.Increment, product.Maximum, product.IsByWeight, product.Tiers, product.NonReturnable)).ToArray();
    }
}
