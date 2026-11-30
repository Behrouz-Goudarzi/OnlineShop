namespace OnlineShop.Services.Catalog.Domain.Products.ValueObjects;

/// <summary>Parser for retailer weight barcodes that encode prefix + PLU + weight grams + EAN-13 check digit.</summary>
internal sealed class WeightedEan13Parser
{
    private readonly string _prefix;
    private readonly int _pluLength;
    private readonly int _weightDigits;
    private readonly int _priceRoundingDigits;
    private readonly MidpointRounding _rounding;

    public WeightedEan13Parser(string prefix, int pluLength, int weightDigits,
        int priceRoundingDigits = 0, MidpointRounding rounding = MidpointRounding.AwayFromZero)
    {
        if (string.IsNullOrWhiteSpace(prefix) || prefix.Any(character => !char.IsAsciiDigit(character)))
            throw new ArgumentException("Barcode prefix must contain digits.", nameof(prefix));
        if (pluLength <= 0 || weightDigits <= 0 || prefix.Length + pluLength + weightDigits != 12)
            throw new ArgumentOutOfRangeException(nameof(pluLength), "Prefix, PLU and weight must occupy exactly 12 digits before the check digit.");
        if (priceRoundingDigits is < 0 or > 4) throw new ArgumentOutOfRangeException(nameof(priceRoundingDigits));
        _prefix = prefix;
        _pluLength = pluLength;
        _weightDigits = weightDigits;
        _priceRoundingDigits = priceRoundingDigits;
        _rounding = rounding;
    }

    public WeightedBarcode Parse(string barcode, decimal pricePerKilogram)
    {
        if (pricePerKilogram <= 0) throw new ArgumentOutOfRangeException(nameof(pricePerKilogram));
        if (barcode is null || barcode.Length != 13 || barcode.Any(character => !char.IsAsciiDigit(character)))
            throw new FormatException("A weighted barcode must be 13 numeric digits.");
        if (!Ean13Checksum.IsValidEan13(barcode)) throw new FormatException("The EAN-13 check digit is invalid.");
        if (!barcode.StartsWith(_prefix, StringComparison.Ordinal)) throw new FormatException("The barcode does not use the configured weight prefix.");

        var plu = barcode.Substring(_prefix.Length, _pluLength);
        var weightPart = barcode.Substring(_prefix.Length + _pluLength, _weightDigits);
        var grams = decimal.Parse(weightPart, System.Globalization.CultureInfo.InvariantCulture);
        if (grams <= 0) throw new FormatException("Encoded weight must be greater than zero grams.");
        var total = decimal.Round(pricePerKilogram * grams / 1000m, _priceRoundingDigits, _rounding);
        return new WeightedBarcode(plu, WeightQuantity.FromGrams(grams), total);
    }
}

internal sealed record WeightedBarcode(string Plu, WeightQuantity Weight, decimal TotalPrice);

internal static class Ean13Checksum
{
    public static bool IsValidEan13(string code)
    {
        if (code.Length != 13 || code.Any(character => !char.IsAsciiDigit(character))) return false;
        var sum = 0;
        for (var index = 0; index < 12; index++)
            sum += (code[index] - '0') * (index % 2 == 0 ? 1 : 3);
        return (10 - sum % 10) % 10 == code[12] - '0';
    }

    public static bool IsValidEan8(string code)
    {
        if (code.Length != 8 || code.Any(character => !char.IsAsciiDigit(character))) return false;
        var sum = 0;
        for (var index = 0; index < 7; index++)
            sum += (code[index] - '0') * (index % 2 == 0 ? 3 : 1);
        return (10 - sum % 10) % 10 == code[7] - '0';
    }
}
