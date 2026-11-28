namespace OnlineShop.Services.Orders;

/// <summary>
/// How far a report may look back and how much it may read in one pass (§10). A report is a bounded
/// projection, never a full table scan: the window is clamped and the row count is capped so a slow
/// query cannot be produced by a large date range or a big catalogue.
/// </summary>
public sealed class ReportOptions
{
    public const string SectionName = "Reports";

    /// <summary>The default window when the caller does not give one, in Tehran days.</summary>
    public int DefaultWindowDays { get; set; } = 30;

    /// <summary>The longest window a caller may ask for; anything longer is clamped to this.</summary>
    public int MaxWindowDays { get; set; } = 366;

    /// <summary>The most orders one report reads before it stops and flags the result as partial.</summary>
    public int MaxOrdersScanned { get; set; } = 50_000;

    /// <summary>How many rows a top-N report returns.</summary>
    public int TopProductsDefault { get; set; } = 10;
}
