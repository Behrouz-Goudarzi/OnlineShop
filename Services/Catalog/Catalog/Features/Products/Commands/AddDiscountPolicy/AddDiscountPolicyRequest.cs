namespace OnlineShop.Services.Catalog.Features.Products.Commands.AddDiscountPolicy;

internal sealed record AddDiscountPolicyRequest(string Name, string Kind, string Type, decimal Value,
    DateTimeOffset StartsAt, DateTimeOffset? EndsAt = null, decimal? MinimumQuantity = null,
    int Priority = 0, bool IsStackable = false);
