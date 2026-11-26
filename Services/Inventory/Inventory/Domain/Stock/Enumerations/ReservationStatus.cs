using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Inventory.Domain.Stock.Enumerations;

/// <summary>Lifecycle of a stock hold. Only Active rows reduce the sellable quantity.</summary>
internal sealed class ReservationStatus : Enumeration
{
    private ReservationStatus(int id, string name, string title) : base(id, name, title) { }

    public static ReservationStatus Active { get; } = new(1, nameof(Active), "رزرو فعال");
    public static ReservationStatus Consumed { get; } = new(2, nameof(Consumed), "مصرف‌شده");
    public static ReservationStatus Released { get; } = new(3, nameof(Released), "آزادشده");
}
