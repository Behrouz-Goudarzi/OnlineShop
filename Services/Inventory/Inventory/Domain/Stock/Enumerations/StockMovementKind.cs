using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Inventory.Domain.Stock.Enumerations;

internal sealed class StockMovementKind : Enumeration
{
    private StockMovementKind(int id, string name, string title) : base(id, name, title) { }
    public static StockMovementKind PurchaseReceipt { get; } = new(1, nameof(PurchaseReceipt), "رسید خرید");
    public static StockMovementKind RetailSale { get; } = new(2, nameof(RetailSale), "فروش حضوری");
    public static StockMovementKind TransferOut { get; } = new(3, nameof(TransferOut), "انتقال خروجی");
    public static StockMovementKind TransferIn { get; } = new(4, nameof(TransferIn), "انتقال ورودی");
    public static StockMovementKind Adjustment { get; } = new(5, nameof(Adjustment), "اصلاح موجودی");
    public static StockMovementKind ReturnRestock { get; } = new(6, nameof(ReturnRestock), "بازگشت مرجوعی");
}
