namespace OnlineShop.Shared.Seedwork.ValueObjects;

public sealed class Currency : ValueObject
{
    public const string IranRial = "IRR";
    public const string IranToman = "TOM";

    public string Code { get; }
    public string Symbol { get; }

    private Currency(string code, string symbol) { Code = code; Symbol = symbol; }

    public static Currency IRR => new(IranRial, "ریال");
    public static Currency TOM => new(IranToman, "تومان");

    public static Currency FromCode(string? code) => code?.Trim().ToUpperInvariant() switch
    {
        IranToman => TOM,
        _ => IRR
    };

    public override string ToString() => Code;

    protected override IEnumerable<object?> GetEqualityComponents() { yield return Code; }
}
