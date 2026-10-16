namespace OnlineShop.Services.Catalog.Features.Products.Commands.AddRelatedProduct;

internal sealed record AddRelatedProductRequest(Guid RelatedProductId, string Kind, int? DisplayOrder = null);
