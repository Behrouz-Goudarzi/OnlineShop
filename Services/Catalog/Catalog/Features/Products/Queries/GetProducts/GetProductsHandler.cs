using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.Enumerations;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Shared.Seedwork.ValueObjects;
using OnlineShop.Shared.Seedwork.Database;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Catalog.Features.Products.Queries.GetProducts;

internal static class GetProductsHandler
{
    internal static async Task<IResult> HandlePublicAsync(
        [AsParameters] GetProductsRequest request,
        ICatalogDbContext db,
        IStockAvailabilityReader stock,
        CancellationToken cancellationToken)
    {
        var query = db.Query<Product>().AsNoTracking().AsSplitQuery().Where(product => product.Status == ProductStatus.Published);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            // §10: the keyboard may produce the Arabic yeh or kaf and Persian digits, so the term is
            // normalized before it is compared with the stored name and description.
            var search = OnlineShop.Shared.Seedwork.Text.PersianText.ForSearch(request.Search);
            query = query.Where(product => product.Name.Contains(search) || product.Description.Contains(search));
        }

        if (Guid.TryParse(request.CategoryId, out var categoryId))
            query = query.Where(product => product.CategoryId == new OnlineShop.Services.Catalog.Domain.Categories.StronglyTypeds.CategoryId(categoryId));

        if (!string.IsNullOrWhiteSpace(request.SalesUnit) && Enumeration.GetAll<SalesUnit>().SingleOrDefault(item => item.Name == request.SalesUnit) is { } salesUnit)
            query = query.Where(product => product.SalesUnit == salesUnit);

        var totalCount = await query.CountAsync(cancellationToken);
        var ordered = ApplyOrdering(query, request.Sort);
        var items = await ordered
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(product => new PublicProductListItem(
                product.Id.Value,
                product.Slug,
                product.Name,
                product.CategoryId.HasValue ? product.CategoryId.Value.Value.ToString() : "",
                product.SalesUnit.Title,
                product.SalesUnit == SalesUnit.Gram ? product.PricingPolicy.PricePerUnit * 1000 : product.PricingPolicy.PricePerUnit,
                 Currency.TOM.Code,
                product.Images.Where(image => image.IsDefault).Select(image => image.Url).FirstOrDefault() ?? "",
                product.Description,
                new ProductQuantityData(
                    product.SalesUnit == SalesUnit.Gram,
                    (int)product.PricingPolicy.MinimumOrderQuantity,
                    (int)product.PricingPolicy.OrderIncrement,
                    product.SalesUnit == SalesUnit.Gram ? 100000 : 9999,
                    product.PricingPolicy.DiscountTiers.Select(tier => new ProductDiscountData((int)tier.MinimumQuantity, tier.Percentage)).ToArray()),
                product.SalesUnit.Name,
                product.SalesUnit.Title,
                product.PricingPolicy.PricePerUnit,
                product.SalesUnit == SalesUnit.Gram ? product.PricingPolicy.PricePerUnit * 1000 : null,
                product.PricingPolicy.MinimumOrderQuantity,
                product.PricingPolicy.OrderIncrement,
                product.Images.Where(image => image.IsDefault).Select(image => image.Url).FirstOrDefault(),
                false,
                0))
            .ToListAsync(cancellationToken);

        // Stock lives in Inventory; the catalog page only borrows the number so the storefront can
        // show «ناموجود» instead of letting a customer order something that cannot ship.
        var availability = await stock.GetAsync(items.Select(item => item.Id).ToArray(), cancellationToken);
        items = items.Select(item => availability.TryGetValue(item.Id, out var snapshot)
            ? item with { Available = snapshot.Available > 0, StockQuantity = snapshot.Available }
            : item with { Available = false, StockQuantity = 0 }).ToList();

        return Results.Ok(new PublicGetProductsResponse(items, totalCount, request.Page, request.PageSize));
    }

    internal static async Task<IResult> HandleAsync(
        [AsParameters] GetProductsRequest request,
        ICatalogDbContext db,
        IStockAvailabilityReader stock,
        CancellationToken cancellationToken)
    {
        var query = db.Query<Product>().AsNoTracking().AsSplitQuery();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = OnlineShop.Shared.Seedwork.Text.PersianText.ForSearch(request.Search);
            query = query.Where(product => product.Name.Contains(search) || product.Description.Contains(search));
        }

        if (Guid.TryParse(request.CategoryId, out var adminCategoryId))
            query = query.Where(product => product.CategoryId == new OnlineShop.Services.Catalog.Domain.Categories.StronglyTypeds.CategoryId(adminCategoryId));

        if (!string.IsNullOrWhiteSpace(request.SalesUnit))
        {
            var salesUnit = Enumeration.GetAll<SalesUnit>().SingleOrDefault(item => item.Name == request.SalesUnit);
            if (salesUnit is not null) query = query.Where(product => product.SalesUnit == salesUnit);
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var status = Enumeration.GetAll<ProductStatus>().SingleOrDefault(item => item.Name == request.Status);
            if (status is not null) query = query.Where(product => product.Status == status);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var ordered = ApplyOrdering(query, request.Sort);
        var items = await ordered
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(product => new ProductListItem(
                product.Id.Value,
                product.Name,
                product.CategoryId.HasValue ? product.CategoryId.Value.Value.ToString() : "",
                product.SalesUnit.Title,
                 product.SalesUnit == SalesUnit.Gram ? product.PricingPolicy.PricePerUnit * 1000 : product.PricingPolicy.PricePerUnit,
                 Currency.TOM.Code,
                product.Images.Where(image => image.IsDefault).Select(image => image.Url).FirstOrDefault() ?? "",
                product.Description,
                 product.Status == ProductStatus.Published,
                null,
                null,
                new ProductQuantityData(
                     product.SalesUnit == SalesUnit.Gram,
                    (int)product.PricingPolicy.MinimumOrderQuantity,
                    (int)product.PricingPolicy.OrderIncrement,
                     product.SalesUnit == SalesUnit.Gram ? 100000 : 9999,
                    product.PricingPolicy.DiscountTiers.Select(tier => new ProductDiscountData(
                        (int)tier.MinimumQuantity, tier.Percentage)).ToArray()),
                product.SalesUnit.Name,
                product.SalesUnit.Title,
                product.PricingPolicy.PricePerUnit,
                 product.SalesUnit == SalesUnit.Gram ? product.PricingPolicy.PricePerUnit * 1000 : null,
                product.PricingPolicy.MinimumOrderQuantity,
                product.PricingPolicy.OrderIncrement,
                product.Status.Name,
                product.Status.Title,
                product.Images.Where(image => image.IsDefault).Select(image => image.Url).FirstOrDefault(),
                0))
            .ToListAsync(cancellationToken);

        var availability = await stock.GetAsync(items.Select(item => item.Id).ToArray(), cancellationToken);
        items = items.Select(item => item with
        {
            StockQuantity = availability.TryGetValue(item.Id, out var snapshot) ? snapshot.Available : 0
        }).ToList();

        return Results.Ok(new GetProductsResponse(items, totalCount, request.Page, request.PageSize));
    }

    // Match the catalog response's price: per kilogram for weighted products, per sales unit otherwise.
    internal static IOrderedQueryable<Product> ApplyOrdering(IQueryable<Product> query, string? sort) => sort switch
    {
        "price-asc" => query.OrderBy(product => product.PricingPolicy.SalesUnit == SalesUnit.Gram
            ? product.PricingPolicy.PricePerUnit * 1000
            : product.PricingPolicy.PricePerUnit).ThenBy(product => product.Id),
        "price-desc" => query.OrderByDescending(product => product.PricingPolicy.SalesUnit == SalesUnit.Gram
            ? product.PricingPolicy.PricePerUnit * 1000
            : product.PricingPolicy.PricePerUnit).ThenBy(product => product.Id),
        _ => query.OrderBy(product => product.Name).ThenBy(product => product.Id)
    };
}
