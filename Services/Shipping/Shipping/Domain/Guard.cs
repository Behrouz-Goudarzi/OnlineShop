namespace OnlineShop.Services.Shipping.Domain;

/// <summary>Shared validation so every shipping aggregate rejects bad input the same way.</summary>
internal static class Guard
{
    internal static string Required(string? value, int maxLength, string field)
    {
        var normalized = value?.Trim();
        if (string.IsNullOrEmpty(normalized)) throw new ArgumentException($"{field} الزامی است.", field);
        return normalized.Length <= maxLength
            ? normalized
            : throw new ArgumentException($"{field} نباید بیشتر از {maxLength} نویسه باشد.", field);
    }

    internal static string? Optional(string? value, int maxLength, string field)
    {
        var normalized = value?.Trim();
        if (string.IsNullOrEmpty(normalized)) return null;
        return normalized.Length <= maxLength
            ? normalized
            : throw new ArgumentException($"{field} نباید بیشتر از {maxLength} نویسه باشد.", field);
    }

    internal static void NotNegative(decimal value, string field)
    {
        if (value < 0) throw new ArgumentOutOfRangeException(field, $"{field} نمی‌تواند منفی باشد.");
    }
}
