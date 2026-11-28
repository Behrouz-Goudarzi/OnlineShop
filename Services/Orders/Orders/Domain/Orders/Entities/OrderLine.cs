using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
namespace OnlineShop.Services.Orders.Domain.Orders.Entities;
internal sealed class OrderLine : Entity<OrderLineId>
{
    private OrderLine(CatalogProductId productId, string productName, decimal unitPrice, decimal quantity, decimal discountPercent, bool nonReturnable) : base(OrderLineId.New()) { ProductId = productId; ProductName = productName; UnitPrice = unitPrice; Quantity = quantity; DiscountPercent = discountPercent; NonReturnable = nonReturnable; }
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
    // D-01: money is whole Rial and every rounding is half-up, exactly like the pricing engine.
    // Keeping the same arithmetic here means the stored order total equals the confirmed quote.
    public decimal Gross => decimal.Round(UnitPrice * Quantity, 0, MidpointRounding.AwayFromZero);
    public decimal Discount => decimal.Round(Gross * DiscountPercent / 100m, 0, MidpointRounding.AwayFromZero);
    public decimal Total => Gross - Discount;
    internal static OrderLine Create(CatalogProductId productId, string productName, decimal unitPrice, decimal quantity, decimal discountPercent = 0, bool nonReturnable = false) => new(productId, productName, unitPrice, quantity, discountPercent, nonReturnable);
}
