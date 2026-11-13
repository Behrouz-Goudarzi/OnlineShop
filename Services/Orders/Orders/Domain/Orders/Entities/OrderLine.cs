using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
namespace OnlineShop.Services.Orders.Domain.Orders.Entities;
internal sealed class OrderLine : Entity<OrderLineId>
{
    private OrderLine(CatalogProductId productId, string productName, decimal unitPrice, decimal quantity, decimal discountPercent) : base(OrderLineId.New()) { ProductId = productId; ProductName = productName; UnitPrice = unitPrice; Quantity = quantity; DiscountPercent = discountPercent; }
    private OrderLine() : base(default) { ProductName = string.Empty; }
    public CatalogProductId ProductId { get; private set; }
    public string ProductName { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal DiscountPercent { get; private set; }
    public decimal Total => decimal.Round(UnitPrice * Quantity * (1 - DiscountPercent / 100), 2, MidpointRounding.AwayFromZero);
    internal static OrderLine Create(CatalogProductId productId, string productName, decimal unitPrice, decimal quantity, decimal discountPercent = 0) => new(productId, productName, unitPrice, quantity, discountPercent);
}
