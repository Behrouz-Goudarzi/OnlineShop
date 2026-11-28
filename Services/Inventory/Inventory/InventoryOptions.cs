namespace OnlineShop.Services.Inventory;

/// <summary>
/// Inventory knobs that the shop owner may change without a deployment. Bound from the
/// <c>Inventory</c> configuration section; the defaults are the documented D-24 values.
/// </summary>
public sealed class InventoryOptions
{
    public const string SectionName = "Inventory";

    /// <summary>Post-sale balance at or below this number raises a low-stock alert (D-24).</summary>
    public int LowStockThreshold { get; set; } = 5;

    /// <summary>How many waiting customers one back-in-stock run notifies (D-24).</summary>
    public int BackInStockBatchSize { get; set; } = 50;

    /// <summary>Where low-stock alerts go. Empty means they stay in the outbox for the admin screen.</summary>
    public string LowStockAlertRecipient { get; set; } = string.Empty;

    /// <summary>A failing message stops being retried after this many attempts and stays visible as failed.</summary>
    public int MaxDispatchAttempts { get; set; } = 10;
}
