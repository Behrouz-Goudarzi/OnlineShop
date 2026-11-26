using System.Globalization;

namespace BackOffice.Data;

/// <summary>Weight-aware quantity text for the admin tables: 1500 grams reads as ۱٫۵ کیلوگرم.</summary>
public static class QuantityText
{
    private static readonly CultureInfo Persian = CultureInfo.GetCultureInfo("fa-IR");

    public static string Format(decimal quantity, string salesUnit) => salesUnit switch
    {
        "Gram" when quantity >= 1000 => $"{Number(quantity / 1000)} کیلوگرم",
        "Gram" => $"{Number(quantity)} گرم",
        _ => $"{Number(quantity)} عدد"
    };

    public static string Policy(decimal minimumQuantity, decimal orderIncrement, string salesUnit) =>
        salesUnit == "Gram"
            ? $"حداقل {Number(minimumQuantity)} · گام {Number(orderIncrement)} گرم"
            : "۱ عدد";

    private static string Number(decimal value) => value.ToString("0.###", Persian);
}
