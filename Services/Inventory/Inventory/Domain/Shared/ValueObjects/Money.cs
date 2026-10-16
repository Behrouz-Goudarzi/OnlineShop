using OnlineShop.Shared.Kernel;
using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Inventory.Domain.Shared.ValueObjects;

internal sealed class Money : ValueObject
{
    private Money(decimal amount, string currency) { Amount = amount; Currency = currency; }
    public decimal Amount { get; }
    public string Currency { get; }
    public static Money Create(decimal amount, string currency)
    {
        var normalizedCurrency = Guard.NotEmpty(currency, nameof(currency)).ToUpperInvariant();
        if (normalizedCurrency.Length != 3) throw new ArgumentException("Currency must be an ISO 4217 code.", nameof(currency));
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        return new(decimal.Round(amount, 4, MidpointRounding.AwayFromZero), normalizedCurrency);
    }
    public Money Multiply(decimal quantity) => Create(Amount * quantity, Currency);
    protected override IEnumerable<object?> GetEqualityComponents() { yield return Amount; yield return Currency; }
}
