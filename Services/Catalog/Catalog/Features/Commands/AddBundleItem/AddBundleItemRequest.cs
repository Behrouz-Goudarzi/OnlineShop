namespace OnlineShop.Services.Catalog.Features.Commands.AddBundleItem;

internal sealed record AddBundleItemRequest(Guid ComponentProductId, decimal Quantity);
