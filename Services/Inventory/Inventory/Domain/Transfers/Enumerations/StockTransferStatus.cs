namespace OnlineShop.Services.Inventory.Domain.Transfers.Enumerations;

/// <summary>
/// The life of a warehouse transfer. A transfer moves stock between two locations; the goods are
/// only in transit while the status is <see cref="InTransit"/>, so a lost parcel never silently
/// appears in the destination balance.
/// </summary>
public enum StockTransferStatus
{
    Requested = 1,
    InTransit = 2,
    PartiallyReceived = 3,
    Received = 4,
    Cancelled = 5
}
