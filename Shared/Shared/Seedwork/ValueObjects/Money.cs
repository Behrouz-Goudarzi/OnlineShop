namespace OnlineShop.Shared.Seedwork.ValueObjects;

public sealed class Money : ValueObject
{
    private const decimal RialPerToman = 10m;

    public decimal Amount { get; }
    public Currency Currency { get; }

    private Money(decimal amount, Currency currency) { Amount = amount; Currency = currency; }

    public static Money FromRial(decimal amount) => new(amount, Currency.IRR);
    public static Money FromToman(decimal amount) => new(amount, Currency.TOM);

    public Money ToToman() => Currency.Equals(Currency.IRR) ? new(Amount / RialPerToman, Currency.TOM) : this;
    public Money ToRial() => Currency.Equals(Currency.TOM) ? new(Amount * RialPerToman, Currency.IRR) : this;

    public override string ToString() => $"{Amount} {Currency.Symbol}";

    protected override IEnumerable<object?> GetEqualityComponents() { yield return Amount; yield return Currency; }
}
