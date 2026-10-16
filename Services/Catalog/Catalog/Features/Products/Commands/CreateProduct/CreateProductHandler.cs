using Microsoft.AspNetCore.Http;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.Entities;
using OnlineShop.Services.Catalog.Domain.Products.Enumerations;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Services.Catalog.Domain.Products.ValueObjects;
using OnlineShop.Services.Catalog.Domain.Categories.StronglyTypeds;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.CreateProduct;

internal static class CreateProductHandler
{
    internal static async Task<IResult> HandleAsync(
        ICatalogDbContext db,
    CreateProductRequest request,
    CancellationToken cancellationToken)
    {
        var tiers = request.QuantityDiscounts?.Select(tier =>
     QuantityDiscountTier.Create(tier.MinimumQuantity, tier.Percentage));

        Product product = request.SalesUnit switch
        {
            "Gram" => Product.Create(request.Name, request.Description, request.Price,
                request.MinimumQuantity, request.QuantityIncrement, new CategoryId(request.CategoryId)),
            "Piece" => Product.CreateByPiece(request.Name, request.Description, request.Price, tiers, new CategoryId(request.CategoryId)),
            "Package" => Product.CreatePackaged(request.Name, request.Description, request.Price, tiers, new CategoryId(request.CategoryId)),
            "Bundle" => Product.CreateBundle(request.Name, request.Description, request.Price,
                (request.BundleItems ?? []).Select(item => BundleItem.Create(new ProductId(item.ProductId), item.Quantity)), tiers, new CategoryId(request.CategoryId)),
            _ => throw new ArgumentException("Unsupported sales unit.", nameof(request.SalesUnit))
        };

        db.Set<Product>().Add(product);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/catalog/products/{product.Id.Value}", new CreateProductResponse(product.Id.Value, product.SalesUnit.Name));
    }
}
