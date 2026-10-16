using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Inventory.Domain.Purchasing.Enumerations;

internal sealed class PurchaseReceiptStatus : Enumeration
{
    private PurchaseReceiptStatus(int id, string name, string title) : base(id, name, title) { }
    public static PurchaseReceiptStatus Draft { get; } = new(1, nameof(Draft), "پیش‌نویس");
    public static PurchaseReceiptStatus Received { get; } = new(2, nameof(Received), "دریافت‌شده");
    public static PurchaseReceiptStatus Cancelled { get; } = new(3, nameof(Cancelled), "لغوشده");
}
