namespace OnlineShop.Services.Loyalty;

/// <summary>
/// The club's numbers, all configurable so the owner can change them without a deploy (D-38).
/// </summary>
public sealed class LoyaltyOptions
{
    public const string SectionName = "Loyalty";

    /// <summary>Points earned per 1,000 of the display currency on a paid order.</summary>
    public int PointsPerThousand { get; set; } = 1;

    /// <summary>How many days of spend decide the tier.</summary>
    public int TierWindowDays { get; set; } = 365;

    /// <summary>Points expire this many days after they were earned.</summary>
    public int PointsExpireDays { get; set; } = 365;

    /// <summary>Silver, Gold and Platinum thresholds on the window spend.</summary>
    public decimal SilverThreshold { get; set; } = 5_000_000m;
    public decimal GoldThreshold { get; set; } = 20_000_000m;
    public decimal PlatinumThreshold { get; set; } = 50_000_000m;

    /// <summary>Points the inviter and the invitee get when the invitee's first order is paid.</summary>
    public int ReferralInviterPoints { get; set; } = 200;
    public int ReferralInviteePoints { get; set; } = 100;

    /// <summary>A cart is abandoned after this many hours without activity.</summary>
    public int AbandonedAfterHours { get; set; } = 6;

    /// <summary>How many reminders one cart may receive.</summary>
    public int MaxReminders { get; set; } = 2;

    /// <summary>Hours between two reminders for the same cart.</summary>
    public int ReminderGapHours { get; set; } = 24;

    /// <summary>A cart older than this is closed instead of reminded.</summary>
    public int CloseAfterDays { get; set; } = 30;
}
