using System.Text;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Shared.Seedwork;

/// <summary>
/// Delivery address rules shared by the address book (Identity) and one-page checkout (Orders).
/// A phone and a postal code are stored the way the shop compares them, so two spellings of the
/// same number never become two addresses (D-13: Persian digits are folded to ASCII).
/// </summary>
public static class AddressRules
{
    /// <summary>
    /// A mobile number is stored as 11 ASCII digits starting with 0. Persian and Arabic digits are
    /// normalized first because a customer types them on a Persian keyboard.
    /// </summary>
    public static string NormalizePhone(string? value)
    {
        var digits = Digits(value);
        if (digits.StartsWith("98", StringComparison.Ordinal) && digits.Length == 12) digits = "0" + digits[2..];
        if (digits.Length != 11 || !digits.StartsWith('0'))
            throw new DomainException(ErrorCodes.ShippingAddressInvalid,
                "شمارهٔ تماس تحویل‌گیرنده معتبر نیست.", 400);
        return digits;
    }

    /// <summary>A postal code is exactly ten digits after normalization.</summary>
    public static string NormalizePostalCode(string? value)
    {
        var digits = Digits(value);
        if (digits.Length != 10)
            throw new DomainException(ErrorCodes.ShippingAddressInvalid, "کد پستی باید ده رقم باشد.", 400);
        return digits;
    }

    /// <summary>City comparison ignores Arabic/Persian yeh and kaf differences and surrounding space.</summary>
    public static string NormalizeCity(string? value) =>
        (value ?? string.Empty).Trim().Replace('ي', 'ی').Replace('ك', 'ک').Replace("\u200c", string.Empty)
            .Normalize(NormalizationForm.FormC);

    /// <summary>Required free text with a length ceiling; the label is what the customer sees.</summary>
    public static string Required(string? value, int max, string label)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            throw new DomainException(ErrorCodes.ShippingAddressInvalid, $"{label} الزامی است.", 400);
        if (trimmed.Length > max)
            throw new DomainException(ErrorCodes.ShippingAddressInvalid, $"{label} بیش از {max} کاراکتر است.", 400);
        return trimmed;
    }

    private static string Digits(string? value)
    {
        var builder = new StringBuilder(value?.Length ?? 0);
        foreach (var character in value ?? string.Empty)
        {
            if (character is >= '\u0660' and <= '\u0669') builder.Append((char)('0' + (character - '\u0660')));
            else if (character is >= '\u06F0' and <= '\u06F9') builder.Append((char)('0' + (character - '\u06F0')));
            else if (char.IsAsciiDigit(character)) builder.Append(character);
        }
        return builder.ToString();
    }
}
