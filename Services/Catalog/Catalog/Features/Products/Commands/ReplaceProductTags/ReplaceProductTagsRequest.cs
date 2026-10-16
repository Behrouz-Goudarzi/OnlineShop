namespace OnlineShop.Services.Catalog.Features.Products.Commands.ReplaceProductTags;

internal sealed record ReplaceProductTagsRequest(IReadOnlyCollection<string> Tags);
