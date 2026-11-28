namespace OnlineShop.Services.Loyalty.Domain.AbandonedCarts.Enumerations;

public enum AbandonedCartStatus
{
    /// <summary>Still idle; a reminder is allowed.</summary>
    Open = 1,
    /// <summary>At least one reminder went out.</summary>
    Reminded = 2,
    /// <summary>An order was placed from the cart.</summary>
    Converted = 3,
    /// <summary>Too old to remind; kept for the report.</summary>
    Closed = 4
}
