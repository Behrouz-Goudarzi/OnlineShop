using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Inventory.Domain.Locations.Enumerations;

internal sealed class StockLocationKind : Enumeration
{
    private StockLocationKind(int id, string name, string title) : base(id, name, title) { }
    public static StockLocationKind RetailStore { get; } = new(1, nameof(RetailStore), "فروشگاه حضوری");
    public static StockLocationKind HomeWarehouse { get; } = new(2, nameof(HomeWarehouse), "انبار منزل");
    public static StockLocationKind Warehouse { get; } = new(3, nameof(Warehouse), "انبار");
}
