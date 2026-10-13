using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;

namespace OnlineShop.Services.Catalog.Domain.Products.Events;

internal sealed record ProductCreatedDomainEvent(ProductId ProductId, DateTimeOffset OccurredOn) : IDomainEvent;
