using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Catalog.Domain.Products.Enumerations;

internal sealed class ProductStatus : Enumeration
{
    private ProductStatus(int id, string name, string title) : base(id, name, title) { }

    public static ProductStatus Draft { get; } = new(1, nameof(Draft), "پیش‌نویس");
    public static ProductStatus Published { get; } = new(2, nameof(Published), "منتشرشده");
    public static ProductStatus Archived { get; } = new(3, nameof(Archived), "بایگانی‌شده");
}
