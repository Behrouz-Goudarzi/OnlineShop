using OnlineShop.Storefront.Models;

namespace OnlineShop.Storefront.Application.Interfaces;

public interface IProductApiClient
{
    Task<ProductPage> GetProductsAsync(ProductQuery query, CancellationToken cancellationToken = default);
    Task<Product> GetProductAsync(string id, CancellationToken cancellationToken = default);
}
public interface ICategoryApiClient
{
    Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken cancellationToken = default);
}
public interface ICartApiClient
{
    Task<CartSnapshot> GetCartAsync(CancellationToken cancellationToken = default);
    Task<CartSnapshot> AddItemAsync(CartItemRequest request, CancellationToken cancellationToken = default);
    Task<CartSnapshot> SetQuantityAsync(string lineId, int quantity, CancellationToken cancellationToken = default);
    Task<CartSnapshot> RemoveItemAsync(string lineId, CancellationToken cancellationToken = default);
}
public interface IPromotionApiClient
{
    Task<IReadOnlyList<Promotion>> GetPromotionsAsync(CancellationToken cancellationToken = default);
}
public interface IAdvertisingApiClient
{
    Task<IReadOnlyList<Advertisement>> GetAdvertisementsAsync(int placement, string? productId = null, Guid? contentPageId = null, CancellationToken cancellationToken = default);
    Task TrackImpressionAsync(string id, CancellationToken cancellationToken = default);
    Task TrackClickAsync(string id, CancellationToken cancellationToken = default);
}
public interface IAddressApiClient
{
    Task<IReadOnlyList<Address>> GetAddressesAsync(CancellationToken cancellationToken = default);
}
public interface IDeliveryApiClient
{
    Task<IReadOnlyList<DeliverySlot>> GetSlotsAsync(string addressId, CancellationToken cancellationToken = default);
}
public interface IShippingApiClient
{
    Task<IReadOnlyList<ShippingMethod>> GetShippingMethodsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ShippingMethod>> GetShippingMethodsForZoneAsync(string zoneId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ShippingZone>> GetShippingZonesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ShippingSlot>> GetShippingSlotsAsync(string? zoneId = null, string? methodId = null, CancellationToken cancellationToken = default);
    Task<ShippingQuote> GetShippingQuoteAsync(ShippingQuoteRequest request, CancellationToken cancellationToken = default);
}
public interface IOrderApiClient
{
    Task<IReadOnlyList<OrderReceipt>> GetOrdersAsync(CancellationToken cancellationToken = default);
    Task<OrderReceipt> PlaceOrderAsync(OrderRequest request, CancellationToken cancellationToken = default);
}
public interface IAccountApiClient
{
    Task<AccountSummary> GetAccountAsync(CancellationToken cancellationToken = default);
}
public interface IWishlistApiClient
{
    Task<IReadOnlyList<Product>> GetWishlistAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Product>> SetSavedAsync(string productId, bool saved, CancellationToken cancellationToken = default);
}
public interface IProductCommentApiClient
{
    Task<IReadOnlyList<ProductComment>> GetCommentsAsync(string productId, CancellationToken cancellationToken = default);
    Task AddCommentAsync(string productId, string text, CancellationToken cancellationToken = default);
}
