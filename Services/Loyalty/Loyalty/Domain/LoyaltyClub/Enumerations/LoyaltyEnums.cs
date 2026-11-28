namespace OnlineShop.Services.Loyalty.Domain.LoyaltyClub.Enumerations;

/// <summary>Why points moved. Every row is append-only, so a clawback is a new negative row.</summary>
public enum LoyaltyTransactionKind
{
    /// <summary>Earned on a paid order line.</summary>
    Earn = 1,
    /// <summary>Spent at checkout.</summary>
    Spend = 2,
    /// <summary>Expired because the club did not use them in time.</summary>
    Expire = 3,
    /// <summary>Taken back because the line was returned (D-07).</summary>
    Clawback = 4,
    /// <summary>Adjusted by the shop.</summary>
    Adjustment = 5
}

/// <summary>
/// Tiers are thresholds on the spend of the last <c>Loyalty:TierWindowDays</c>. The number is stored
/// on the account so a list can be filtered without recomputing the window.
/// </summary>
public enum LoyaltyTier
{
    Bronze = 1,
    Silver = 2,
    Gold = 3,
    Platinum = 4
}
