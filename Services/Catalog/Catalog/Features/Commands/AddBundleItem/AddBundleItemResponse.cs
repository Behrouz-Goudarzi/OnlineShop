namespace OnlineShop.Services.Catalog.Features.Commands.AddBundleItem;

internal sealed record AddBundleItemResponse(Guid ProductId, Guid ComponentProductId, decimal Quantity);
