using OnlineShop.Storefront.Application.Interfaces;
using OnlineShop.Storefront.Models;

namespace OnlineShop.Storefront.Infrastructure.Api;

public sealed class ProductApiClient(HttpClient http, StorefrontOptions options, PublicDataCache cache)
    : JsonApiClient(http), IProductApiClient
{
    public Task<ProductPage> GetProductsAsync(ProductQuery query, CancellationToken cancellationToken = default)
    {
        var path = $"{options.Endpoints.Products}?search={Uri.EscapeDataString(query.Search ?? "")}" +
            $"&categoryId={Uri.EscapeDataString(query.CategoryId ?? "")}&collection={Uri.EscapeDataString(query.Collection)}" +
            $"&sort={Uri.EscapeDataString(query.Sort)}&salesUnit={Uri.EscapeDataString(query.SalesUnit ?? "")}" +
            $"&page={query.Page}&pageSize={query.PageSize}";
        return cache.GetAsync(path, () => SendAsync<ProductPage>(HttpMethod.Get, path, null, CancellationToken.None), cancellationToken);
    }
    public Task<Product> GetProductAsync(string id, CancellationToken cancellationToken = default) =>
        cache.GetAsync($"product:{id}", () => SendAsync<Product>(HttpMethod.Get, IdPath(options.Endpoints.Products, id), null, CancellationToken.None), cancellationToken);
}
public sealed class CategoryApiClient(HttpClient http, StorefrontOptions options, PublicDataCache cache)
    : JsonApiClient(http), ICategoryApiClient
{
    public Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken cancellationToken = default) =>
        cache.GetAsync<IReadOnlyList<Category>>("categories", () => SendAsync<IReadOnlyList<Category>>(HttpMethod.Get, options.Endpoints.Categories, null, CancellationToken.None), cancellationToken);
}
public sealed class CartApiClient(HttpClient http, StorefrontOptions options) : JsonApiClient(http), ICartApiClient
{
    private readonly string cartId = Guid.NewGuid().ToString("D");
    private Action<HttpRequestMessage> CartHeader => request => request.Headers.TryAddWithoutValidation("X-Cart-Id", cartId);
    public Task<CartSnapshot> GetCartAsync(CancellationToken cancellationToken = default) => SendAsync<CartSnapshot>(HttpMethod.Get, options.Endpoints.Cart, null, cancellationToken, CartHeader);
    public Task<CartSnapshot> AddItemAsync(CartItemRequest request, CancellationToken cancellationToken = default) => SendAsync<CartSnapshot>(HttpMethod.Post, options.Endpoints.Cart + "/items", request, cancellationToken, CartHeader);
    public Task<CartSnapshot> SetQuantityAsync(string lineId, int quantity, CancellationToken cancellationToken = default) => SendAsync<CartSnapshot>(HttpMethod.Put, IdPath(options.Endpoints.Cart + "/items", lineId), new QuantityRequest(quantity), cancellationToken, CartHeader);
    public Task<CartSnapshot> RemoveItemAsync(string lineId, CancellationToken cancellationToken = default) => SendAsync<CartSnapshot>(HttpMethod.Delete, IdPath(options.Endpoints.Cart + "/items", lineId), null, cancellationToken, CartHeader);
}
public sealed class CommerceApiClient(HttpClient http, StorefrontOptions options, Application.State.AuthSession session) : JsonApiClient(http),
    IPromotionApiClient, IAdvertisingApiClient, IAddressApiClient, IDeliveryApiClient, IOrderApiClient, IAccountApiClient, IWishlistApiClient, IProductCommentApiClient
    , IShippingApiClient
{
    public Task<IReadOnlyList<Promotion>> GetPromotionsAsync(CancellationToken cancellationToken = default) => SendAsync<IReadOnlyList<Promotion>>(HttpMethod.Get, options.Endpoints.Promotions, null, cancellationToken);
    public Task<IReadOnlyList<Advertisement>> GetAdvertisementsAsync(int placement, string? productId = null, Guid? contentPageId = null, CancellationToken cancellationToken = default)
    {
        var queryParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(productId)) queryParts.Add($"productId={Uri.EscapeDataString(productId)}");
        if (contentPageId is not null) queryParts.Add($"contentPageId={contentPageId}");
        var query = queryParts.Count == 0 ? "" : "?" + string.Join("&", queryParts);
        return SendAsync<IReadOnlyList<Advertisement>>(HttpMethod.Get, $"{options.Endpoints.Advertising}/{placement}{query}", null, cancellationToken);
    }
    public Task TrackImpressionAsync(string id, CancellationToken cancellationToken = default) => SendNoContentAsync(HttpMethod.Post, $"api/advertising/campaigns/{Uri.EscapeDataString(id)}/impression", cancellationToken);
    public Task TrackClickAsync(string id, CancellationToken cancellationToken = default) => SendNoContentAsync(HttpMethod.Post, $"api/advertising/campaigns/{Uri.EscapeDataString(id)}/click", cancellationToken);
    public Task<IReadOnlyList<Address>> GetAddressesAsync(CancellationToken cancellationToken = default) => SendAsync<IReadOnlyList<Address>>(HttpMethod.Get, options.Endpoints.Addresses, null, cancellationToken);
    public Task<IReadOnlyList<DeliverySlot>> GetSlotsAsync(string addressId, CancellationToken cancellationToken = default) => SendAsync<IReadOnlyList<DeliverySlot>>(HttpMethod.Get, options.Endpoints.DeliverySlots + "?addressId=" + Uri.EscapeDataString(addressId), null, cancellationToken);
    public Task<IReadOnlyList<ShippingMethod>> GetShippingMethodsAsync(CancellationToken cancellationToken = default) => SendAsync<IReadOnlyList<ShippingMethod>>(HttpMethod.Get, options.Endpoints.Shipping + "/methods", null, cancellationToken);
    public Task<IReadOnlyList<ShippingMethod>> GetShippingMethodsForZoneAsync(string zoneId, CancellationToken cancellationToken = default) => SendAsync<IReadOnlyList<ShippingMethod>>(HttpMethod.Get, options.Endpoints.Shipping + "/zones/" + Uri.EscapeDataString(zoneId) + "/methods", null, cancellationToken);
    public Task<IReadOnlyList<ShippingZone>> GetShippingZonesAsync(CancellationToken cancellationToken = default) => SendAsync<IReadOnlyList<ShippingZone>>(HttpMethod.Get, options.Endpoints.Shipping + "/zones", null, cancellationToken);
    public Task<IReadOnlyList<ShippingSlot>> GetShippingSlotsAsync(string? zoneId = null, string? methodId = null, CancellationToken cancellationToken = default) => SendAsync<IReadOnlyList<ShippingSlot>>(HttpMethod.Get, options.Endpoints.Shipping + "/slots?zoneId=" + Uri.EscapeDataString(zoneId ?? "") + "&methodId=" + Uri.EscapeDataString(methodId ?? ""), null, cancellationToken);
    public Task<ShippingQuote> GetShippingQuoteAsync(ShippingQuoteRequest request, CancellationToken cancellationToken = default) => SendAsync<ShippingQuote>(HttpMethod.Post, options.Endpoints.Shipping + "/quote", request, cancellationToken);
    public async Task<IReadOnlyList<OrderReceipt>> GetOrdersAsync(CancellationToken cancellationToken = default)
    {
        var page = await SendAsync<OrderPageResponse>(HttpMethod.Get, options.Endpoints.Orders + "?page=1&pageSize=50", null, cancellationToken);
        return page.Items.Select(item => new OrderReceipt(item.Id.ToString(), item.Status, item.Total, item.Currency)).ToArray();
    }
    public Task<OrderReceipt> PlaceOrderAsync(OrderRequest request, CancellationToken cancellationToken = default) =>
        SendAsync<OrderReceipt>(HttpMethod.Post, options.Endpoints.Orders, request, cancellationToken,
            message => message.Headers.TryAddWithoutValidation("Idempotency-Key", Guid.NewGuid().ToString("N")));
    public Task<AccountSummary> GetAccountAsync(CancellationToken cancellationToken = default) => SendAsync<AccountSummary>(HttpMethod.Get, options.Endpoints.Account, null, cancellationToken, request =>
    {
        if (!string.IsNullOrWhiteSpace(session.AccessToken))
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", session.AccessToken);
    });
    public async Task<IReadOnlyList<Product>> GetWishlistAsync(CancellationToken cancellationToken = default) => await ProductsFromIds(await SendAsync<IReadOnlyList<string>>(HttpMethod.Get, options.Endpoints.Wishlist, null, cancellationToken), cancellationToken);
    public async Task<IReadOnlyList<Product>> SetSavedAsync(string productId, bool saved, CancellationToken cancellationToken = default) => await ProductsFromIds(await SendAsync<IReadOnlyList<string>>(saved ? HttpMethod.Post : HttpMethod.Delete, saved ? options.Endpoints.Wishlist : IdPath(options.Endpoints.Wishlist, productId), saved ? new WishlistRequest(productId) : null, cancellationToken), cancellationToken);
    private async Task<IReadOnlyList<Product>> ProductsFromIds(IReadOnlyList<string> ids, CancellationToken ct) => (await Task.WhenAll(ids.Select(id => SendAsync<Product>(HttpMethod.Get, IdPath("api/catalog/products", id), null, ct)))).ToArray();
    public Task<IReadOnlyList<ProductComment>> GetCommentsAsync(string productId, CancellationToken cancellationToken = default) => SendAsync<IReadOnlyList<ProductComment>>(HttpMethod.Get, $"api/products/{Uri.EscapeDataString(productId)}/comments", null, cancellationToken);
    public async Task AddCommentAsync(string productId, string text, CancellationToken cancellationToken = default) { await SendAsync<ProductComment>(HttpMethod.Post, $"api/products/{Uri.EscapeDataString(productId)}/comments", new CommentRequest(text), cancellationToken); }
}
