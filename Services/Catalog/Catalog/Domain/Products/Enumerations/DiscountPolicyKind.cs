using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Catalog.Domain.Products.Enumerations;

internal sealed class DiscountPolicyKind : Enumeration
{
    private DiscountPolicyKind(int id, string name, string title) : base(id, name, title) { }
    public static DiscountPolicyKind General { get; } = new(1, nameof(General), "تخفیف عمومی");
    public static DiscountPolicyKind Campaign { get; } = new(2, nameof(Campaign), "تخفیف کمپینی");
    public static DiscountPolicyKind Seasonal { get; } = new(3, nameof(Seasonal), "تخفیف مناسبتی");
}
