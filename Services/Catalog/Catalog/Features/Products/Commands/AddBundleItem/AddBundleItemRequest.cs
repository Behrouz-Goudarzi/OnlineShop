namespace OnlineShop.Services.Catalog.Features.Products.Commands.AddBundleItem;

internal sealed record AddBundleItemRequest(Guid ComponentProductId, decimal Quantity);
