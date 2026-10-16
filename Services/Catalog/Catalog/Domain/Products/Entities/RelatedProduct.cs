using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Catalog.Domain.Products.Enumerations;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;

namespace OnlineShop.Services.Catalog.Domain.Products.Entities;

/// <summary>Curated aggregate-owned reference to another product; not an EF navigation.</summary>
internal sealed class RelatedProduct : Entity<Guid>
{
    private RelatedProduct(Guid id, ProductId productId, RelatedProductKind kind, int displayOrder) : base(id)
    {
        if (productId.IsEmpty) throw new ArgumentException("A related product is required.", nameof(productId));
        ArgumentOutOfRangeException.ThrowIfNegative(displayOrder);
        ProductId = productId;
        Kind = kind ?? throw new ArgumentNullException(nameof(kind));
        DisplayOrder = displayOrder;
    }

    public ProductId ProductId { get; }
    public RelatedProductKind Kind { get; }
    public int DisplayOrder { get; private set; }

    internal static RelatedProduct Create(ProductId productId, RelatedProductKind kind, int displayOrder) =>
        new(Guid.NewGuid(), productId, kind, displayOrder);
    internal void ChangeDisplayOrder(int displayOrder)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(displayOrder);
        DisplayOrder = displayOrder;
    }
}
