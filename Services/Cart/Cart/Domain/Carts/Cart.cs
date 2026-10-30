using OnlineShop.Services.Cart.Domain.Carts.Entities;
using OnlineShop.Services.Cart.Domain.Carts.StronglyTypeds;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Shared.Seedwork.ValueObjects;

namespace OnlineShop.Services.Cart.Domain.Carts;

internal sealed class Cart : AggregateRoot<CartId>
{
    private readonly List<CartLine> _lines = [];
    private Cart(CartId id) : base(id) { }
    private Cart() : base(default) { }

    public Currency Currency { get; private set; } = Currency.IRR;
    public IReadOnlyCollection<CartLine> Lines => _lines.AsReadOnly();

    public static Cart Create(CartId id) => new(id) { Currency = Currency.IRR };
    public static Cart Create(CartId id, Currency currency) => new(id) { Currency = currency };

    public CartLine Add(CatalogProductSnapshot product, int quantity)
    {
        if (quantity < 1) throw InvalidQuantity();
        var productId = CatalogProductId.From(product.ProductId);
        var tiers = product.DiscountTiers ?? [];
        var line = _lines.FirstOrDefault(item => item.ProductId == productId);
        if (line is null)
        {
            line = CartLine.Create(productId, product.Name, product.UnitPrice, quantity, product.ByWeight,
                ToInt(product.MinimumQuantity), ToInt(product.Increment), ToInt(product.MaximumQuantity), DiscountFor(quantity, tiers));
            _lines.Add(line);
        }
        else
        {
            var targetQuantity = checked(line.Quantity + quantity);
            line.Refresh(product, targetQuantity, DiscountFor(targetQuantity, tiers));
        }
        return line;
    }

    public void Set(CatalogProductSnapshot product, int quantity)
    {
        var id = CatalogProductId.From(product.ProductId);
        var line = _lines.FirstOrDefault(item => item.ProductId == id)
            ?? throw new KeyNotFoundException("Product is not in the cart.");
        if (quantity < 1) throw InvalidQuantity();
        var discount = DiscountFor(quantity, product.DiscountTiers ?? []);
        line.Refresh(product, quantity, discount);
    }

    public CartLine? Remove(CatalogProductId productId)
    {
        var line = _lines.FirstOrDefault(item => item.ProductId == productId);
        if (line is not null) _lines.Remove(line);
        return line;
    }

    private static decimal DiscountFor(decimal quantity, IReadOnlyList<CatalogQuantityDiscountTier> tiers) =>
        tiers.OrderByDescending(tier => tier.MinimumQuantity)
            .FirstOrDefault(tier => quantity >= tier.MinimumQuantity)?.Percentage ?? 0;

    private static int ToInt(decimal value) => value is >= 1 and <= int.MaxValue && value == decimal.Truncate(value)
        ? decimal.ToInt32(value)
        : throw InvalidQuantity();

    private static ArgumentOutOfRangeException InvalidQuantity() =>
        new("quantity", "مقدار درخواستی با حداقل، گام یا سقف مجاز محصول سازگار نیست.");
}
