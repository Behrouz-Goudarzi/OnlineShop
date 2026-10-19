using System.Text.Json.Serialization;

namespace OnlineShop.Storefront.Models;

// Explicit metadata keeps HTTP serialization reliable when the WASM host is trimmed.
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(Product))]
[JsonSerializable(typeof(ProductPage))]
[JsonSerializable(typeof(IReadOnlyList<Category>))]
[JsonSerializable(typeof(CartSnapshot))]
[JsonSerializable(typeof(CartItemRequest))]
[JsonSerializable(typeof(QuantityRequest))]
[JsonSerializable(typeof(IReadOnlyList<Promotion>))]
[JsonSerializable(typeof(IReadOnlyList<Advertisement>))]
[JsonSerializable(typeof(IReadOnlyList<Address>))]
[JsonSerializable(typeof(IReadOnlyList<DeliverySlot>))]
[JsonSerializable(typeof(IReadOnlyList<ShippingMethod>))]
[JsonSerializable(typeof(IReadOnlyList<ShippingZone>))]
[JsonSerializable(typeof(IReadOnlyList<ShippingSlot>))]
[JsonSerializable(typeof(ShippingQuoteRequest))]
[JsonSerializable(typeof(ShippingQuote))]
[JsonSerializable(typeof(IReadOnlyList<OrderReceipt>))]
[JsonSerializable(typeof(OrderReceipt))]
[JsonSerializable(typeof(OrderRequest))]
[JsonSerializable(typeof(OrderLineRequest))]
[JsonSerializable(typeof(AccountSummary))]
[JsonSerializable(typeof(IReadOnlyList<Product>))]
[JsonSerializable(typeof(WishlistRequest))]
[JsonSerializable(typeof(IReadOnlyList<string>))]
[JsonSerializable(typeof(IReadOnlyList<ProductComment>))]
[JsonSerializable(typeof(CommentRequest))]
[JsonSerializable(typeof(ModerateCommentRequest))]
internal partial class StorefrontJsonContext : JsonSerializerContext;
