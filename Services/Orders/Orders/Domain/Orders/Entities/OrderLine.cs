using OnlineShop.Shared.Seedwork;
namespace OnlineShop.Services.Orders.Domain.Orders.Entities;
internal sealed class OrderLine : Entity<Guid>
{
    private OrderLine(Guid productId, string productName, decimal unitPrice, decimal quantity) : base(Guid.NewGuid()) { ProductId = productId; ProductName = productName; UnitPrice = unitPrice; Quantity = quantity; }
    private OrderLine() : base(Guid.Empty) { ProductName = string.Empty; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal Total => UnitPrice * Quantity;
    internal static OrderLine Create(Guid productId, string productName, decimal unitPrice, decimal quantity) => new(productId, productName, unitPrice, quantity);
}
