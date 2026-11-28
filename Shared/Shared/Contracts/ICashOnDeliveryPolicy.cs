namespace OnlineShop.Shared.Contracts;

/// <summary>D-09: whether this order may be paid cash on delivery.</summary>
public sealed record CashOnDeliveryDecision(bool Allowed, string? Reason, string? Code);

/// <summary>
/// Payments owns the cash-on-delivery rules (amount ceiling, enabled cities). Orders asks before it
/// writes an order, so a COD order that the shop cannot collect is rejected up front.
/// </summary>
public interface ICashOnDeliveryPolicy
{
    CashOnDeliveryDecision Evaluate(decimal orderTotal, string? city);
}
