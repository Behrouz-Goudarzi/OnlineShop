namespace OnlineShop.Storefront.Application.Localization;

public static class CurrencyDisplay
{
    public static string Label(string? code) => code?.Trim().ToUpperInvariant() switch
    {
        "IRR" => "ریال",
        "TOM" => "تومان",
        _ => code ?? string.Empty
    };
}
