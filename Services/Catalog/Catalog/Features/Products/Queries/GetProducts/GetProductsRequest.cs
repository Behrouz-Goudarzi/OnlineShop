namespace OnlineShop.Services.Catalog.Features.Products.Queries.GetProducts;

internal sealed record GetProductsRequest(
    string? Search = null,
    string? CategoryId = null,
    string? SalesUnit = null,
    string? Status = null,
    string? Sort = "name",
    int Page = 1,
    int PageSize = 20);
