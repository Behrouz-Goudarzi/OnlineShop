using OnlineShop.Shared.Seedwork.ValueObjects;

namespace OnlineShop.Shared.Seedwork;

public sealed class CurrencyOptions
{
    public const string SectionName = "Currency";

    public string Display { get; set; } = Currency.IranToman;
    public string Payment { get; set; } = Currency.IranRial;

    public Currency DisplayCurrency => Currency.FromCode(Display);
    public Currency PaymentCurrency => Currency.FromCode(Payment);
}
