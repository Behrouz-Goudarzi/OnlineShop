using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Catalog.Domain.Products.Enumerations;

internal sealed class DiscountType : Enumeration
{
    private DiscountType(int id, string name, string title) : base(id, name, title) { }
    public static DiscountType Percentage { get; } = new(1, nameof(Percentage), "درصدی");
    public static DiscountType FixedAmount { get; } = new(2, nameof(FixedAmount), "مبلغ ثابت");
}
