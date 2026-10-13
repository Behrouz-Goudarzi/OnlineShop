using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Catalog.Domain.Products.Enumerations;

internal sealed class SalesUnit : Enumeration
{
    private SalesUnit(int id, string name, string title) : base(id, name, title) { }

    public static SalesUnit Gram { get; } = new(1, nameof(Gram), "گرم");
    public static SalesUnit Piece { get; } = new(2, nameof(Piece), "عدد");
    public static SalesUnit Package { get; } = new(3, nameof(Package), "بسته");
    public static SalesUnit Bundle { get; } = new(4, nameof(Bundle), "پکیج");
}
