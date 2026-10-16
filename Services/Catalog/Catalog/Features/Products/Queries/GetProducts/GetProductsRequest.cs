namespace OnlineShop.Services.Catalog.Features.Products.Queries.GetProducts;

internal sealed record GetProductsRequest(
    string? Search = null,
    string? SalesUnit = null,
    string? Status = null,
    int Page = 1,
    int PageSize = 20);
