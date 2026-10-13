using OnlineShop.Shared.Kernel;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;

namespace OnlineShop.Services.Catalog.Domain.Products.Entities;

internal sealed class ProductImage : Entity<ProductImageId>
{
    private ProductImage(ProductImageId id, string url, string alternativeText, int displayOrder, bool isDefault)
        : base(id)
    {
        Url = Guard.NotEmpty(url, nameof(url));
        AlternativeText = Guard.NotEmpty(alternativeText, nameof(alternativeText));
        DisplayOrder = displayOrder < 0
            ? throw new ArgumentOutOfRangeException(nameof(displayOrder))
            : displayOrder;
        IsDefault = isDefault;
    }

    public string Url { get; private set; }
    public string AlternativeText { get; private set; }
    public int DisplayOrder { get; private set; }
    public bool IsDefault { get; private set; }

    internal static ProductImage Create(string url, string alternativeText, int displayOrder, bool isDefault) =>
        new(ProductImageId.New(), url, alternativeText, displayOrder, isDefault);

    internal void MarkAsDefault() => IsDefault = true;
    internal void ClearDefault() => IsDefault = false;
    internal void ChangeDisplayOrder(int displayOrder) => DisplayOrder = displayOrder;
}
