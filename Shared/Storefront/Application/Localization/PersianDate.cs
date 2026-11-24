using System.Globalization;

namespace OnlineShop.Storefront.Application.Localization;

/// <summary>
/// Formats dates the way Iranian shoppers read them: Jalali calendar with Persian digits.
/// Falls back to the Gregorian value when a date sits outside the Jalali range.
/// </summary>
public static class PersianDate
{
    private static readonly PersianCalendar Calendar = new();

    /// <summary>Month and day, for chart axes and compact lists.</summary>
    public static string Short(DateTimeOffset value)
    {
        if (!InRange(value)) return Digits(value.ToLocalTime().ToString("MM/dd", CultureInfo.InvariantCulture));
        var local = value.ToLocalTime().DateTime;
        return Digits($"{Calendar.GetMonth(local):00}/{Calendar.GetDayOfMonth(local):00}");
    }

    /// <summary>Full year, month and day, for order and comment timestamps.</summary>
    public static string Long(DateTimeOffset value)
    {
        if (!InRange(value)) return Digits(value.ToLocalTime().ToString("yyyy/MM/dd", CultureInfo.InvariantCulture));
        var local = value.ToLocalTime().DateTime;
        return Digits($"{Calendar.GetYear(local):0000}/{Calendar.GetMonth(local):00}/{Calendar.GetDayOfMonth(local):00}");
    }

    public static string Digits(string value) => value
        .Replace('0', '۰').Replace('1', '۱').Replace('2', '۲').Replace('3', '۳').Replace('4', '۴')
        .Replace('5', '۵').Replace('6', '۶').Replace('7', '۷').Replace('8', '۸').Replace('9', '۹');

    private static bool InRange(DateTimeOffset value)
    {
        var local = value.ToLocalTime().DateTime;
        return local.Year >= Calendar.MinSupportedDateTime.Year && local.Year <= Calendar.MaxSupportedDateTime.Year;
    }
}
