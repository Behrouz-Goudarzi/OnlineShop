namespace OnlineShop.Services.Catalog.Features.Products.Commands.ChangeProductCategory;

/// <summary>A null category removes the product from any category.</summary>
internal sealed record ChangeProductCategoryRequest(Guid? CategoryId);
