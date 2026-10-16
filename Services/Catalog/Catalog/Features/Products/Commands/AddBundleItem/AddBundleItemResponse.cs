namespace OnlineShop.Services.Catalog.Features.Products.Commands.AddBundleItem;

internal sealed record AddBundleItemResponse(Guid ProductId, Guid ComponentProductId, decimal Quantity);
