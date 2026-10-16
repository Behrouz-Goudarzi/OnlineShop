namespace OnlineShop.Services.Cart.Features.Cart;
internal sealed record CartItemRequest(string ProductId,int Quantity);
internal sealed record QuantityRequest(int Quantity);
internal sealed record CartSnapshotResponse(IReadOnlyList<CartLineResponse> Items,decimal Subtotal,decimal DeliveryFee,decimal Discount,decimal Total,string Currency);
internal sealed record CartLineResponse(string Id,CartProductResponse Product,int Quantity,decimal LineTotal,decimal Discount,decimal DiscountPercent,decimal? EffectiveUnitPrice);
internal sealed record CartProductResponse(string Id,string Name,string CategoryId,string Unit,decimal Price,string Currency,string ImageUrl,string Description,bool Available,decimal? OriginalPrice,string? Badge,CartQuantityPolicy QuantityPolicy);
internal sealed record CartQuantityPolicy(bool ByWeight,int MinimumQuantity,int Step,int MaximumQuantity,IReadOnlyList<object> DiscountTiers);
