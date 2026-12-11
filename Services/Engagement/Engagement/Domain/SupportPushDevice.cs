namespace OnlineShop.Services.Engagement.Domain;

internal sealed record SupportPushDevice(string Id, Guid OwnerId, string Endpoint);
