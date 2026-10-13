using OnlineShop.Shared.Kernel;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;

namespace OnlineShop.Services.Catalog.Domain.Products.Entities;

internal sealed class BundleItem : Entity<Guid>
{
    private BundleItem(Guid id, ProductId productId, decimal quantity) : base(id)
    {
        if (productId.IsEmpty)
            throw new ArgumentException("A bundle item must reference a product.", nameof(productId));

        ProductId = productId;
        Quantity = Guard.Positive(quantity, nameof(quantity));
    }

    public ProductId ProductId { get; }
    public decimal Quantity { get; }

    public static BundleItem Create(ProductId productId, decimal quantity) =>
        new(Guid.NewGuid(), productId, quantity);
}
