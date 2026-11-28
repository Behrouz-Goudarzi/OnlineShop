using OnlineShop.Services.Returns.Domain.ReturnRequests.StronglyTypeds;
using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Returns.Domain.ReturnRequests;

/// <summary>
/// One returned line. It stores what the customer actually paid for the line (after the line
/// discount) and the quantity bought, so the refund can be proportional (D-07) without asking the
/// Orders module again at refund time.
/// </summary>
public sealed class ReturnLine : Entity<ReturnLineId>
{
    private ReturnLine() : base(ReturnLineId.Empty) { ProductName = string.Empty; }

    private ReturnLine(ReturnLineId id, Guid productId, string productName, decimal quantity,
        decimal boughtQuantity, decimal paidLineTotal) : base(id)
    {
        ProductId = productId;
        ProductName = productName;
        Quantity = quantity;
        BoughtQuantity = boughtQuantity;
        PaidLineTotal = paidLineTotal;
    }

    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; }
    /// <summary>How much of the line is coming back.</summary>
    public decimal Quantity { get; private set; }
    /// <summary>How much of the line the customer bought.</summary>
    public decimal BoughtQuantity { get; private set; }
    /// <summary>What the customer paid for the whole line, after its own discount.</summary>
    public decimal PaidLineTotal { get; private set; }

    /// <summary>The share of the paid amount that belongs to the returned quantity, whole Rial.</summary>
    public decimal RefundableAmount =>
        BoughtQuantity <= 0 ? 0 : decimal.Round(PaidLineTotal * Quantity / BoughtQuantity, 0, MidpointRounding.AwayFromZero);

    internal static ReturnLine Create(Guid productId, string productName, decimal quantity,
        decimal boughtQuantity, decimal paidLineTotal) =>
        new(ReturnLineId.New(), productId, productName, quantity, boughtQuantity, paidLineTotal);
}
