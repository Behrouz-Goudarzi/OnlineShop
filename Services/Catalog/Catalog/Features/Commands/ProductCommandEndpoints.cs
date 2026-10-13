using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Builder;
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
using Microsoft.AspNetCore.Http;

namespace OnlineShop.Services.Catalog.Features.Commands;

internal static class ProductCommandEndpoints
{
    internal static IEndpointRouteBuilder MapProductCommandEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/catalog/products", CreateProductEndpoint.HandleAsync)
            .WithName("CreateCatalogProduct");
        endpoints.MapPut("/api/catalog/products/{productId:guid}", UpdateProductDetailsEndpoint.HandleAsync).WithName("UpdateCatalogProductDetails");
        endpoints.MapPatch("/api/catalog/products/{productId:guid}/price", ChangeProductPriceEndpoint.HandleAsync).WithName("ChangeCatalogProductPrice");
        endpoints.MapPost("/api/catalog/products/{productId:guid}/images", AddProductImageEndpoint.HandleAsync).WithName("AddCatalogProductImage");
        endpoints.MapPut("/api/catalog/products/{productId:guid}/images/{imageId:guid}/default", SetDefaultProductImageEndpoint.HandleAsync).WithName("SetCatalogProductDefaultImage");
        endpoints.MapDelete("/api/catalog/products/{productId:guid}/images/{imageId:guid}", RemoveProductImageEndpoint.HandleAsync).WithName("RemoveCatalogProductImage");
        endpoints.MapPost("/api/catalog/products/{productId:guid}/discount-policies", AddDiscountPolicyEndpoint.HandleAsync).WithName("AddCatalogDiscountPolicy");
        endpoints.MapDelete("/api/catalog/products/{productId:guid}/discount-policies/{policyId:guid}", RemoveDiscountPolicyEndpoint.HandleAsync).WithName("RemoveCatalogDiscountPolicy");
        endpoints.MapPost("/api/catalog/products/{productId:guid}/publish", PublishProductEndpoint.HandleAsync).WithName("PublishCatalogProduct");
        endpoints.MapPost("/api/catalog/products/{productId:guid}/archive", ArchiveProductEndpoint.HandleAsync).WithName("ArchiveCatalogProduct");
        endpoints.MapPost("/api/catalog/products/{productId:guid}/bundle-items", AddBundleItemEndpoint.HandleAsync).WithName("AddCatalogBundleItem");
        endpoints.MapPut("/api/catalog/products/{productId:guid}/quantity-discounts", ChangeDiscountTiersEndpoint.HandleAsync).WithName("ChangeCatalogQuantityDiscounts");

        return endpoints;
    }
}
