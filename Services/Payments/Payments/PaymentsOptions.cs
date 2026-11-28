namespace OnlineShop.Services.Payments;

/// <summary>
/// Payment knobs the owner can change without a deployment. Bound from the <c>Payments</c> section;
/// the defaults are the documented D-25 values.
/// </summary>
public sealed class PaymentsOptions
{
    public const string SectionName = "Payments";

    /// <summary>How long a pending payment waits for a callback before the verify job asks the provider.</summary>
    public int VerifyAfterMinutes { get; set; } = 15;

    /// <summary>After this long an unverified payment is marked failed so the order can expire cleanly.</summary>
    public int AbandonAfterMinutes { get; set; } = 120;

    /// <summary>
    /// D-09: the largest order total that may be paid cash on delivery, expressed in the same unit
    /// as the order total the customer sees (the configured display currency, Toman by default).
    /// </summary>
    public decimal CodMaxAmount { get; set; } = 500_000m;

    /// <summary>D-09: the cities where cash on delivery is offered. Empty means every city.</summary>
    public string[] CodCities { get; set; } = [];
}
