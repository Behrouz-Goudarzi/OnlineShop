using System.Globalization;
using System.Text;

namespace OnlineShop.Shared.Seedwork.Text;

/// <summary>
/// Persian text handling shared by search, slugs and exports (§10). The Iranian keyboard produces
/// the Arabic yeh and kaf, a copy can carry a zero-width non-joiner, and a customer may type a
/// number with Persian or Arabic digits; all of those must compare equal to the Latin shape.
/// </summary>
public static class PersianText
{
    private const char ArabicYeh = '\u064A';   // ي
    private const char PersianYeh = '\u06CC';  // ی
    private const char ArabicKaf = '\u0643';   // ك
    private const char PersianKaf = '\u06A9';  // ک
    private const char ZeroWidthNonJoiner = '\u200C';

    /// <summary>Folds the Arabic letter shapes to their Persian form and the digits to ASCII.</summary>
    public static string Normalize(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        var builder = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            builder.Append(ch switch
            {
                ArabicYeh or '\u0649' => PersianYeh,
                ArabicKaf => PersianKaf,
                >= '\u06F0' and <= '\u06F9' => (char)('0' + (ch - '\u06F0')),
                >= '\u0660' and <= '\u0669' => (char)('0' + (ch - '\u0660')),
                _ => ch
            });
        }
        return builder.ToString();
    }

    /// <summary>The comparable form used for search and uniqueness: normalized, ZWNJ stripped, lower case.</summary>
    public static string ForSearch(string? value)
    {
        var normalized = Normalize(value).Replace(ZeroWidthNonJoiner.ToString(), " ");
        var builder = new StringBuilder(normalized.Length);
        var lastWasSpace = false;
        foreach (var ch in normalized)
        {
            if (char.IsWhiteSpace(ch))
            {
                if (!lastWasSpace) builder.Append(' ');
                lastWasSpace = true;
                continue;
            }
            builder.Append(char.ToLowerInvariant(ch));
            lastWasSpace = false;
        }
        return builder.ToString().Trim();
    }

    /// <summary>Digits as a Persian reader expects them, for display only.</summary>
    public static string ToPersianDigits(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        var builder = new StringBuilder(value.Length);
        foreach (var ch in value) builder.Append(ch is >= '0' and <= '9' ? (char)('\u06F0' + (ch - '0')) : ch);
        return builder.ToString();
    }

    /// <summary>
    /// A URL slug that keeps the Persian letters, folds the interchangeable shapes to one spelling and
    /// replaces everything else with a single dash. Two names that normalize the same produce one slug,
    /// which is the point: a link must not depend on how the name was typed.
    /// </summary>
    public static string Slugify(string? value)
    {
        var normalized = Normalize(value).Replace(ZeroWidthNonJoiner.ToString(), string.Empty);
        var builder = new StringBuilder(normalized.Length);
        var lastWasDash = false;
        foreach (var ch in normalized)
        {
            if (char.IsLetterOrDigit(ch))
            {
                builder.Append(char.ToLowerInvariant(ch));
                lastWasDash = false;
            }
            else if (ch is ' ' or '-' or '_' or '.')
            {
                if (!lastWasDash && builder.Length > 0) builder.Append('-');
                lastWasDash = true;
            }
        }
        var slug = builder.ToString().Trim('-');
        return slug.Length == 0 ? "item" : slug;
    }

    /// <summary>True when the text is only an e-mail, a phone or digits, i.e. it carries no Persian letters.</summary>
    public static bool IsAscii(string? value) =>
        !string.IsNullOrEmpty(value) && value.All(ch => ch < 128);

    /// <summary>Formats a UTC instant as the ISO-like Tehran local date, used in exports.</summary>
    public static string LocalDate(DateTimeOffset instant, TimeZoneInfo tehran) =>
        instant.ToOffset(tehran.GetUtcOffset(instant.UtcDateTime)).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
}
