namespace OnlineShop.Storefront.Models;

// Example storefront contracts. Map these to the actual backend before enabling live mode.
public sealed record Product(string Id, string Name, string CategoryId, string Unit,
    decimal Price, string Currency, string ImageUrl, string Description,
    bool Available = true, decimal? OriginalPrice = null, string? Badge = null, ProductQuantityPolicy? QuantityPolicy = null,
    string? SalesUnit = null, decimal? PricePerUnit = null, decimal? PricePerKilogram = null,
    IReadOnlyList<BundleItem>? BundleItems = null)
{
    [System.Text.Json.Serialization.JsonIgnore] public ProductQuantityPolicy Purchase => QuantityPolicy ?? ProductQuantityPolicy.Each;
}
public sealed record BundleItem(string ProductId, decimal Quantity, string? Name = null, string? Unit = null);
public sealed record Category(string Id, string Name, string Icon, string? ImageUrl = null, string? ImageAlternativeText = null);
public sealed record ProductQuery(string? Search = null, string? CategoryId = null,
    string Collection = "all", string Sort = "name", string? SalesUnit = null, int Page = 1, int PageSize = 12);
public sealed record ProductPage(IReadOnlyList<Product> Items, int TotalCount);
public sealed record CartLine(string Id, Product Product, int Quantity, decimal LineTotal, decimal Discount = 0, decimal DiscountPercent = 0, decimal? EffectiveUnitPrice = null);
public sealed record CartSnapshot(IReadOnlyList<CartLine> Items, decimal Subtotal,
    decimal DeliveryFee, decimal Discount, decimal Total, string Currency)
{
    public static CartSnapshot Empty { get; } = new([], 0, 0, 0, 0, "TOM");
    public int ItemCount => Items.Sum(x => x.Product.Purchase.ByWeight ? 1 : x.Quantity);
}
public sealed record CartItemRequest(string ProductId, int Quantity);
public sealed record QuantityRequest(int Quantity);
public sealed record Promotion(string Id, string Title, string Description, string? CategoryId);
public sealed record Advertisement(string Id, string Name, string Title, string? Description, string? ImageUrl, string TargetUrl, int Placement, Guid? ProductId, Guid? ContentPageId, bool RequireDisclosure = true);
public sealed record Address(string Id, string Label, string Summary);
public sealed record DeliverySlot(string Id, string Label);
public sealed record ShippingMethod(string Id, string Name, string Code, string? Description, int DeliveryType, decimal BaseFee, decimal? FreeOverAmount, int EstimatedDays, bool Active = true);
public sealed record ShippingZone(string Id, string Name, string Code, string? Province, string? City, bool Active = true);
public sealed record ShippingSlot(string Id, string Name, int? DayOfWeek, string StartTime, string EndTime, int Capacity, string? ZoneId = null, string? MethodId = null, bool Active = true);
public sealed record ShippingQuote(string ZoneId, string MethodId, decimal Subtotal, decimal Fee);
public sealed record ShippingQuoteRequest(decimal Subtotal, Guid ZoneId, Guid MethodId, Guid? DeliverySlotId = null);
public sealed record OrderRequest(string AddressId, string DeliverySlotId, string CustomerName = "Online customer", string? PaymentChannelId = null, IReadOnlyList<OrderLineRequest>? Lines = null, bool Confirm = false, Guid? ShippingMethodId = null, Guid? ShippingZoneId = null, decimal ShippingFee = 0);
public sealed record OrderLineRequest(string ProductId, decimal Quantity);
public sealed record OrderReceipt(string Id, string Status, decimal Total, string Currency = "TOM");
public sealed record OrderPageResponse(IReadOnlyList<OrderListItemResponse> Items, int Page, int PageSize, int TotalCount);
public sealed record OrderListItemResponse(Guid Id, string CustomerName, DateTimeOffset CreatedAt, string Status, decimal Total, int LineCount, string Currency);
public sealed record AccountSummary(string DisplayName, string Email);
public sealed record WishlistRequest(string ProductId);
public sealed record ProductComment(string Id, string ProductId, string DisplayName, string Text, DateTimeOffset CreatedAt, bool IsApproved = true);
public sealed record CommentRequest(string Text);
public sealed record ModerateCommentRequest(bool Approved);

