namespace OnlineShop.Storefront.Application.Localization;

public static class WeightFormatter
{
    public const int GramsPerKilogram = 1000;

    public static string FormatGrams(int grams, Func<decimal, string> formatNumber)
    {
        ArgumentNullException.ThrowIfNull(formatNumber);
        return grams >= GramsPerKilogram
            ? $"{formatNumber(grams / (decimal)GramsPerKilogram)} کیلوگرم"
            : $"{formatNumber(grams)} گرم";
    }
}
