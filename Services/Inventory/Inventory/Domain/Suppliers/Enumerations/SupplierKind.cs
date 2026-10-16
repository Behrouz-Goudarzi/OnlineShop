using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Inventory.Domain.Suppliers.Enumerations;

internal sealed class SupplierKind : Enumeration
{
    private SupplierKind(int id, string name, string title) : base(id, name, title) { }
    public static SupplierKind Wholesaler { get; } = new(1, nameof(Wholesaler), "بنکدار");
    public static SupplierKind Manufacturer { get; } = new(2, nameof(Manufacturer), "تولیدکننده");
    public static SupplierKind Distributor { get; } = new(3, nameof(Distributor), "توزیع‌کننده");
}
