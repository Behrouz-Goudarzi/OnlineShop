using Microsoft.AspNetCore.Http;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.Entities;
using OnlineShop.Services.Catalog.Domain.Products.Enumerations;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Services.Catalog.Domain.Products.ValueObjects;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Catalog.Features.Commands.CreateProduct;

internal static class CreateProductHandler
{
    internal static async Task<IResult> HandleAsync(
        IWriteDbContext db,
    CreateProductRequest request,
    CancellationToken cancellationToken)
    {
        var tiers = request.QuantityDiscounts?.Select(tier =>
     QuantityDiscountTier.Create(tier.MinimumQuantity, tier.Percentage));

        Product product = request.SalesUnit switch
        {
            "Gram" => Product.Create(request.Name, request.Description, request.Price,
                request.MinimumQuantity, request.QuantityIncrement),
            "Piece" => Product.CreateByPiece(request.Name, request.Description, request.Price, tiers),
            "Package" => Product.CreatePackaged(request.Name, request.Description, request.Price, tiers),
            "Bundle" => Product.CreateBundle(request.Name, request.Description, request.Price,
                (request.BundleItems ?? []).Select(item => BundleItem.Create(new ProductId(item.ProductId), item.Quantity)), tiers),
            _ => throw new ArgumentException("Unsupported sales unit.", nameof(request.SalesUnit))
        };

        db.Set<Product>().Add(product);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/catalog/products/{product.Id.Value}", new CreateProductResponse(product.Id.Value, product.SalesUnit.Name));
    }
}
