using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Catalog.Domain.Categories.StronglyTypeds;

namespace OnlineShop.Services.Catalog.Domain.Categories.Events;

internal sealed record CategoryCreatedDomainEvent(CategoryId CategoryId, DateTimeOffset OccurredOn) : IDomainEvent;
