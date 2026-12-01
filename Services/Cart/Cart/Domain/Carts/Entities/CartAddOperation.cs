using OnlineShop.Services.Cart.Domain.Carts.StronglyTypeds;
using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Cart.Domain.Carts.Entities;

internal sealed class CartAddOperation : Entity<Guid>
{
    private CartAddOperation(Guid id, CartId cartId, CatalogProductId productId, int quantity) : base(id)
    {
        CartId = cartId;
        ProductId = productId;
        Quantity = quantity;
    }

    private CartAddOperation() : base(Guid.Empty) { }

    public CartId CartId { get; private set; }
    public CatalogProductId ProductId { get; private set; }
    public int Quantity { get; private set; }

    internal static CartAddOperation Create(Guid id, CartId cartId, CatalogProductId productId, int quantity)
    {
        if (id == Guid.Empty) throw new ArgumentException("An add operation needs a client idempotency key.", nameof(id));
        if (quantity < 1) throw new ArgumentOutOfRangeException(nameof(quantity));
        return new CartAddOperation(id, cartId, productId, quantity);
    }
}
