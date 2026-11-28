using OnlineShop.Shared.Seedwork;
using OnlineShop.Shared.Seedwork.Errors;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
namespace OnlineShop.Services.Orders.Domain.Orders.Entities;
internal sealed class OrderLine : Entity<OrderLineId>
{
    private OrderLine(CatalogProductId productId, string productName, decimal unitPrice, decimal quantity, decimal discountPercent, bool nonReturnable, decimal taxRate, decimal taxAmount) : base(OrderLineId.New()) { ProductId = productId; ProductName = productName; UnitPrice = unitPrice; Quantity = quantity; DiscountPercent = discountPercent; NonReturnable = nonReturnable; TaxRate = taxRate; TaxAmount = taxAmount; }
    private OrderLine() : base(default) { ProductName = string.Empty; }
    public CatalogProductId ProductId { get; private set; }
    public string ProductName { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal DiscountPercent { get; private set; }
    /// <summary>
    /// D-06: the return policy that applied when the customer bought. Food, perishable, hygiene and
    /// personalised goods are not returnable for a change of mind.
    /// </summary>
    public bool NonReturnable { get; private set; }
    /// <summary>§6: how much of this line has actually left the warehouse.</summary>
    public decimal ShippedQuantity { get; private set; }
    /// <summary>§6: how much of this line was cancelled before it shipped (partial cancel).</summary>
    public decimal CanceledQuantity { get; private set; }
    /// <summary>D-04: the tax rate the pricing engine used, as a fraction (0.09 for 9%).</summary>
    public decimal TaxRate { get; private set; }
    /// <summary>D-04: the tax part of this line, computed by the pricing engine at order time.</summary>
    public decimal TaxAmount { get; private set; }
    // D-01: money is whole Rial and every rounding is half-up, exactly like the pricing engine.
    // Keeping the same arithmetic here means the stored order total equals the confirmed quote.
    public decimal Gross => decimal.Round(UnitPrice * Quantity, 0, MidpointRounding.AwayFromZero);
    public decimal Discount => decimal.Round(Gross * DiscountPercent / 100m, 0, MidpointRounding.AwayFromZero);
    public decimal Total => Gross - Discount;
    /// <summary>What is still owed to the customer: neither shipped nor cancelled.</summary>
    public decimal OutstandingQuantity => Quantity - ShippedQuantity - CanceledQuantity;
    public bool IsFullyShipped => ShippedQuantity >= Quantity;
    public bool IsFullyClosed => ShippedQuantity + CanceledQuantity >= Quantity;
    /// <summary>The money on this line that was cancelled, using the same per-line rounding as the total.</summary>
    public decimal CanceledAmount => Quantity == 0
        ? 0
        : decimal.Round(Total * CanceledQuantity / Quantity, 0, MidpointRounding.AwayFromZero);
    internal static OrderLine Create(CatalogProductId productId, string productName, decimal unitPrice, decimal quantity, decimal discountPercent = 0, bool nonReturnable = false, decimal taxRate = 0, decimal taxAmount = 0) => new(productId, productName, unitPrice, quantity, discountPercent, nonReturnable, taxRate, taxAmount);

    /// <summary>Marks goods as handed to the courier. Never more than what is still outstanding.</summary>
    internal void Ship(decimal quantity)
    {
        if (quantity <= 0)
            throw new DomainException(ErrorCodes.OrderShipmentQuantityInvalid, "مقدار ارسال باید بزرگ‌تر از صفر باشد.", 400);
        if (quantity > OutstandingQuantity)
            throw new DomainException(ErrorCodes.OrderShipmentQuantityInvalid,
                $"برای «{ProductName}» فقط {OutstandingQuantity} واحد باقی مانده است.", 409);
        ShippedQuantity += quantity;
    }

    /// <summary>Cancels goods that have not shipped yet, so the money can be refunded (§6).</summary>
    internal void Cancel(decimal quantity)
    {
        if (quantity <= 0)
            throw new DomainException(ErrorCodes.OrderShipmentQuantityInvalid, "مقدار لغو باید بزرگ‌تر از صفر باشد.", 400);
        if (quantity > OutstandingQuantity)
            throw new DomainException(ErrorCodes.OrderCancelPartialNotAllowed,
                $"برای «{ProductName}» فقط {OutstandingQuantity} واحد قابل لغو است؛ باقی آن ارسال شده است.", 409);
        CanceledQuantity += quantity;
    }
}
