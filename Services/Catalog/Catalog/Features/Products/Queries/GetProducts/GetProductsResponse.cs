namespace OnlineShop.Services.Catalog.Features.Products.Queries.GetProducts;

internal sealed record GetProductsResponse(
    IReadOnlyList<ProductListItem> Items,
    int TotalCount,
    int Page,
    int PageSize);

internal sealed record ProductListItem(
    Guid Id,
    string Name,
    string CategoryId,
    string Unit,
    decimal Price,
    string Currency,
    string ImageUrl,
    string Description,
    bool Available,
    decimal? OriginalPrice,
    string? Badge,
    ProductQuantityData? QuantityPolicy,
    string SalesUnit,
    string SalesUnitTitle,
    decimal PricePerUnit,
    decimal? PricePerKilogram,
    decimal MinimumOrderQuantity,
    decimal OrderIncrement,
    string Status,
    string StatusTitle,
    string? DefaultImageUrl,
    decimal StockQuantity);

internal sealed record ProductQuantityData(
    bool ByWeight,
    int MinimumQuantity,
    int Step,
    int MaximumQuantity,
    IReadOnlyList<ProductDiscountData> DiscountTiers);

internal sealed record ProductDiscountData(int MinimumQuantity, decimal Percent);

internal sealed record PublicGetProductsResponse(
    IReadOnlyList<PublicProductListItem> Items,
    int TotalCount,
    int Page,
    int PageSize);

internal sealed record PublicProductListItem(
    Guid Id,
    string Slug,
    string Name,
    string CategoryId,
    string Unit,
    decimal Price,
    string Currency,
    string ImageUrl,
    string Description,
    ProductQuantityData? QuantityPolicy,
    string SalesUnit,
    string SalesUnitTitle,
    decimal PricePerUnit,
    decimal? PricePerKilogram,
    decimal MinimumOrderQuantity,
    decimal OrderIncrement,
    string? DefaultImageUrl,
    bool Available,
    decimal StockQuantity);
