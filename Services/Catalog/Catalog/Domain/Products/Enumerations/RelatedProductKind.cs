using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Catalog.Domain.Products.Enumerations;

/// <summary>Business intent for a manually curated product recommendation.</summary>
internal sealed class RelatedProductKind : Enumeration
{
    private RelatedProductKind(int id, string name, string title) : base(id, name, title) { }
    public static RelatedProductKind Similar { get; } = new(1, nameof(Similar), "مشابه");
    public static RelatedProductKind Complementary { get; } = new(2, nameof(Complementary), "تکمیل‌کننده");
    public static RelatedProductKind CrossSell { get; } = new(3, nameof(CrossSell), "فروش مکمل");
    public static RelatedProductKind UpSell { get; } = new(4, nameof(UpSell), "ارتقا");
}
