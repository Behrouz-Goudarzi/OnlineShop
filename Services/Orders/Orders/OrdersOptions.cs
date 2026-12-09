namespace OnlineShop.Services.Orders;

/// <summary>
/// Fulfilment knobs the owner can change without a deployment (§6).
/// </summary>
public sealed class OrdersOptions
{
    public const string SectionName = "Orders";

    /// <summary>
    /// How long an order may sit in a fulfilment status (paid, processing, partly shipped) before it
    /// shows up in the SLA queue. 48 hours is the documented default.
    /// </summary>
    public int FulfilmentSlaHours { get; set; } = 48;

    /// <summary>How many rows the SLA queue returns in one page.</summary>
    public int SlaQueuePageSize { get; set; } = 100;

    /// <summary>Registers the separately versioned, idempotent partial-cancellation route.</summary>
    public bool EnableIdempotentPartialCancellationEndpoint { get; set; }

    /// <summary>Registers the separately versioned, read-only cancellation-receipt query.</summary>
    public bool EnableCancellationReceiptQueryEndpoint { get; set; }

    public CancellationRestockWorkerSettings CancellationRestockWorker { get; set; } = new();
}

public sealed class CancellationRestockWorkerSettings
{
    public bool Enabled { get; set; }
    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(1);
    public TimeSpan MinAge { get; set; } = TimeSpan.FromSeconds(30);
    public int BatchSize { get; set; } = 50;
    public TimeSpan BaseBackoff { get; set; } = TimeSpan.FromSeconds(10);
    public TimeSpan MaxBackoff { get; set; } = TimeSpan.FromMinutes(30);
}
