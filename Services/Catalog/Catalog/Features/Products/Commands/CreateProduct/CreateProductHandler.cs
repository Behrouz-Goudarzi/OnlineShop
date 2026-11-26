using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.Entities;
using OnlineShop.Services.Catalog.Domain.Products.Enumerations;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Services.Catalog.Domain.Products.ValueObjects;
using OnlineShop.Services.Catalog.Domain.Categories.StronglyTypeds;
using OnlineShop.Shared.Seedwork.Database;
using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.CreateProduct;

internal static class CreateProductHandler
{
    internal static async Task<IResult> HandleAsync(
        ICatalogDbContext db,
    CreateProductRequest request,
    CancellationToken cancellationToken)
    {
        var tiers = request.QuantityDiscounts?.Select(tier =>
            QuantityDiscountTier.Create(tier.MinimumQuantity, tier.Percentage)).ToArray() ?? [];

        var categoryExists = await db.Query<OnlineShop.Services.Catalog.Domain.Categories.Category>().AsNoTracking()
            .AnyAsync(category => category.Id == new CategoryId(request.CategoryId), cancellationToken);
        if (!categoryExists) throw new KeyNotFoundException("دسته‌بندی انتخاب‌شده پیدا نشد.");

        var salesUnit = Enumeration.FromName<SalesUnit>(request.SalesUnit);
        Product product = salesUnit switch
        {
            _ when salesUnit == SalesUnit.Gram => Product.Create(request.Name, request.Description, request.Price,
                request.MinimumQuantity, request.QuantityIncrement, new CategoryId(request.CategoryId)),
            _ when salesUnit == SalesUnit.Piece => Product.CreateByPiece(request.Name, request.Description, request.Price, tiers, new CategoryId(request.CategoryId)),
            _ when salesUnit == SalesUnit.Package => Product.CreatePackaged(request.Name, request.Description, request.Price, tiers, new CategoryId(request.CategoryId)),
            _ when salesUnit == SalesUnit.Bundle => Product.CreateBundle(request.Name, request.Description, request.Price,
                (request.BundleItems ?? []).Select(item => BundleItem.Create(new ProductId(item.ProductId), item.Quantity)), tiers, new CategoryId(request.CategoryId)),
            _ => throw new ArgumentException("Unsupported sales unit.", nameof(request.SalesUnit))
        };

        // Weighed products are created without tiers, so apply the ones the admin already filled in.
        if (salesUnit == SalesUnit.Gram && tiers.Length > 0)
            product.ChangeDiscountTiers(tiers);

        // The admin uploads the picture before saving, so a product can be complete on its first save.
        if (!string.IsNullOrWhiteSpace(request.ImageUrl))
            product.AddImage(request.ImageUrl.Trim(), request.ImageAlternativeText, isDefault: true);

        db.Set<Product>().Add(product);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/catalog/products/{product.Id.Value}", new CreateProductResponse(product.Id.Value, product.SalesUnit.Name));
    }
}
