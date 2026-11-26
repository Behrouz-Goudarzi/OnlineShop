using ShoppingCart = OnlineShop.Services.Cart.Domain.Carts.Cart;
namespace OnlineShop.Services.Cart.Features.Cart;

internal static class CartMapper
{
    internal static CartSnapshotResponse Map(ShoppingCart cart)
    {
        var currency = cart.Currency.Code;
        var lines = cart.Lines.Select(x => new CartLineResponse(x.ProductId.Value.ToString(),
            new CartProductResponse(
                x.ProductId.Value.ToString(),
            x.ProductName, "", x.ByWeight ? "گرم" : "عدد",
            x.ByWeight ? x.UnitPrice * 1000m : x.UnitPrice, currency,
            "", "", true, null, null,
            new(x.ByWeight, x.MinimumQuantity, x.Increment, x.MaximumQuantity, [])),
            x.Quantity, x.Total, x.Gross - x.Total, x.DiscountPercent, x.Total / x.Quantity)).ToArray();
        var subtotal = lines.Sum(x => x.LineTotal + x.Discount);
        var discount = lines.Sum(x => x.Discount);
        return new(lines, subtotal, 0, discount, subtotal - discount, currency);
    }
}
