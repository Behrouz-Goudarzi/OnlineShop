using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Orders.Domain.Orders.Entities;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
namespace OnlineShop.Services.Orders.Domain.Orders;
internal sealed class Order : AggregateRoot<Guid>
{
    private readonly List<OrderLine> _lines = [];
    private Order(Guid id, string customerName, DateTimeOffset createdAt) : base(id) { CustomerName = string.IsNullOrWhiteSpace(customerName) ? throw new ArgumentException("Customer name is required.") : customerName.Trim(); CreatedAt = createdAt; }
    private Order() : base(Guid.Empty) { CustomerName = string.Empty; }
    public string CustomerName { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public OrderStatus Status { get; private set; } = OrderStatus.Draft;
    public Guid? PaymentChannelId { get; private set; }
    public IReadOnlyCollection<OrderLine> Lines => _lines.AsReadOnly();
    public decimal Total => _lines.Sum(x => x.Total);
    public static Order Create(string customerName) => new(Guid.NewGuid(), customerName, DateTimeOffset.UtcNow);
    public void SetPaymentChannel(Guid paymentChannelId) { if (paymentChannelId == Guid.Empty) throw new ArgumentException("Payment channel is required."); PaymentChannelId = paymentChannelId; }
    public void AddLine(Guid productId, string productName, decimal unitPrice, decimal quantity)
    {
        if (Status != OrderStatus.Draft) throw new InvalidOperationException("Only draft orders can be changed.");
        if (productId == Guid.Empty || string.IsNullOrWhiteSpace(productName) || unitPrice < 0 || quantity <= 0) throw new ArgumentException("Invalid order line.");
        _lines.Add(OrderLine.Create(productId, productName, unitPrice, quantity));
    }
    public void Confirm() { if (_lines.Count == 0) throw new InvalidOperationException("An order must contain at least one line."); if (Status != OrderStatus.Draft) throw new InvalidOperationException("Only draft orders can be confirmed."); Status = OrderStatus.Confirmed; }
    public void ChangeStatus(OrderStatus status)
    {
        if (status == OrderStatus.Draft || (Status == OrderStatus.Cancelled && status != OrderStatus.Cancelled)) throw new InvalidOperationException("Invalid order status transition.");
        Status = status;
    }
}
