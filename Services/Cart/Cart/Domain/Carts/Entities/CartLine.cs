using OnlineShop.Services.Cart.Domain.Carts.StronglyTypeds;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Cart.Domain.Carts.Entities;

internal sealed class CartLine : Entity<CartLineId>
{
    private CartLine(CatalogProductId productId, string name, decimal price, int quantity, bool byWeight,
        int minimum, int increment, int maximum, decimal discountPercent) : base(CartLineId.New())
    {
        ProductId = productId;
        ProductName = name;
        UnitPrice = price;
        Quantity = quantity;
        ByWeight = byWeight;
        MinimumQuantity = minimum;
        Increment = increment;
        MaximumQuantity = maximum;
        DiscountPercent = discountPercent;
        Validate(quantity);
    }

    private CartLine() : base(default) => ProductName = string.Empty;

    public CatalogProductId ProductId { get; private set; }
    public string ProductName { get; private set; }
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }
    public bool ByWeight { get; private set; }
    public int MinimumQuantity { get; private set; }
    public int Increment { get; private set; }
    public int MaximumQuantity { get; private set; }
    public decimal DiscountPercent { get; private set; }
    public decimal Gross => decimal.Round(UnitPrice * Quantity, 2, MidpointRounding.AwayFromZero);
    public decimal Total => decimal.Round(Gross * (1 - DiscountPercent / 100), 2, MidpointRounding.AwayFromZero);

    internal static CartLine Create(CatalogProductId productId, string name, decimal price, int quantity,
        bool weight, int min, int step, int max, decimal discountPercent) =>
        new(productId, name, price, quantity, weight, min, step, max, discountPercent);

    internal void Refresh(CatalogProductSnapshot product, int quantity, decimal discountPercent)
    {
        ProductName = product.Name;
        UnitPrice = product.UnitPrice;
        ByWeight = product.ByWeight;
        MinimumQuantity = ToInt(product.MinimumQuantity, nameof(product.MinimumQuantity));
        Increment = ToInt(product.Increment, nameof(product.Increment));
        MaximumQuantity = ToInt(product.MaximumQuantity, nameof(product.MaximumQuantity));
        Set(quantity, discountPercent);
    }

    internal void Add(int quantity, decimal discountPercent) => Set(checked(Quantity + quantity), discountPercent);

    internal void Set(int quantity, decimal discountPercent = 0)
    {
        Validate(quantity);
        Quantity = quantity;
        DiscountPercent = discountPercent;
    }

    private void Validate(int quantity)
    {
        if (MinimumQuantity <= 0 || Increment <= 0 || MaximumQuantity < MinimumQuantity
            || quantity < MinimumQuantity || quantity > MaximumQuantity
            || (quantity - MinimumQuantity) % Increment != 0)
            throw new ArgumentOutOfRangeException(nameof(quantity),
                $"تعداد باید حداقل {MinimumQuantity}، حداکثر {MaximumQuantity} و با گام {Increment} باشد.");
    }

    private static int ToInt(decimal value, string parameter) => value is >= 1 and <= int.MaxValue && value == decimal.Truncate(value)
        ? decimal.ToInt32(value)
        : throw new ArgumentOutOfRangeException(parameter, "مقادیر سیاست خرید باید عدد صحیح مثبت باشند.");
}
