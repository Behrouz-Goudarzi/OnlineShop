using System.Globalization;

namespace OnlineShop.Shared.Seedwork.Time;

/// <summary>
/// D-13: every instant is stored in UTC and every window the shop promises (a report period, a
/// delivery slot, a flash sale) is defined in Tehran local time. One place owns that conversion so a
/// report and a slot cannot disagree about where a day starts.
/// </summary>
public static class TehranClock
{
    private static readonly TimeZoneInfo Zone = Resolve();

    /// <summary>The Windows or IANA id of the Asia/Tehran zone, whichever this host knows.</summary>
    public static string TimeZoneId => Zone.Id;

    public static TimeZoneInfo TimeZone => Zone;

    private static TimeZoneInfo Resolve()
    {
        foreach (var id in new[] { "Asia/Tehran", "Iran Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }
        // A host without the zone database still must not crash; UTC is the documented fallback.
        return TimeZoneInfo.Utc;
    }

    /// <summary>The UTC instant at which the given Tehran calendar day begins.</summary>
    public static DateTimeOffset StartOfDayUtc(DateOnly day)
    {
        var local = day.ToDateTime(TimeOnly.MinValue);
        return new DateTimeOffset(local, Zone.GetUtcOffset(local));
    }

    /// <summary>The UTC instant just after the given Tehran calendar day, i.e. the next day's start.</summary>
    public static DateTimeOffset EndOfDayExclusiveUtc(DateOnly day) => StartOfDayUtc(day.AddDays(1));

    /// <summary>Today in Tehran, which is what an admin means by "today".</summary>
    public static DateOnly Today(DateTimeOffset utcNow) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(utcNow, Zone).DateTime);

    /// <summary>The Tehran calendar date of a stored UTC instant.</summary>
    public static DateOnly ToLocalDate(DateTimeOffset instant) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, Zone).DateTime);

    /// <summary>A Jalali date string, the form a Persian reader expects, used in exports.</summary>
    public static string ToJalali(DateTimeOffset instant)
    {
        var local = TimeZoneInfo.ConvertTime(instant, Zone).DateTime;
        var calendar = new PersianCalendar();
        return string.Format(CultureInfo.InvariantCulture, "{0:0000}/{1:00}/{2:00}",
            calendar.GetYear(local), calendar.GetMonth(local), calendar.GetDayOfMonth(local));
    }
}
