using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;

namespace OnlineShop.Services.Catalog.Domain.Products.Entities;

/// <summary>
/// §10: one retired product address. When a product is renamed its old slug lands here, so a link
/// that was shared years ago still answers with a redirect to the current page instead of a 404.
/// </summary>
internal sealed class ProductSlugHistory : Entity<Guid>
{
    private ProductSlugHistory(Guid id, ProductId productId, string slug, DateTimeOffset retiredAt) : base(id)
    {
        ProductId = productId;
        Slug = slug;
        RetiredAt = retiredAt;
    }

    private ProductSlugHistory() : base(default) { Slug = string.Empty; }

    public ProductId ProductId { get; private set; }
    public string Slug { get; private set; }
    public DateTimeOffset RetiredAt { get; private set; }

    internal static ProductSlugHistory Create(ProductId productId, string slug, DateTimeOffset retiredAt) =>
        new(Guid.NewGuid(), productId, slug, retiredAt);
}
