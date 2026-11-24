using OnlineShop.Storefront.Application.Interfaces;
using OnlineShop.Storefront.Models;
using OnlineShop.Storefront.Infrastructure.Api;

namespace WebApp.Infrastructure.Demo;

// Explicit development fixtures. State is per DI scope, in memory only.
public sealed class DemoStoreApiClient : IProductApiClient, ICategoryApiClient, ICartApiClient,
    IPromotionApiClient, IAdvertisingApiClient, IAddressApiClient, IDeliveryApiClient, IShippingApiClient, IOrderApiClient, IAccountApiClient, IWishlistApiClient, IProductCommentApiClient
{
    private static readonly Category[] Categories = [new("produce", "Fruit & vegetables", "basket"),
        new("dairy", "Dairy & eggs", "package"), new("bakery", "Bakery", "shop"),
        new("pantry", "Pantry", "box"), new("drinks", "Drinks", "cart")];
    private static readonly Product[] Products = [
        Item("avocado", "Perfectly ripe avocados", "produce", "2 pieces", 3.80m, 4.50m, "Fresh pick"),
        Item("tomato", "Sweet cherry tomatoes", "produce", "Sold by weight", 9.60m, null, "Seasonal"),
        Item("milk", "Organic whole milk", "dairy", "1 litre", 2.90m, null, null),
        Item("bread", "Slow baked sourdough", "bakery", "500 g loaf", 4.20m, null, "Baked daily"),
        Item("orange", "Sunshine oranges", "produce", "Sold by weight", 3.60m, 4.00m, "Good value"),
        Item("eggs", "Free range eggs", "dairy", "6 pack", 3.20m, null, null),
        Item("oats", "Whole grain oats", "pantry", "500 g", 2.60m, null, null),
        Item("juice", "Pressed apple juice", "drinks", "750 ml", 3.90m, 4.80m, "Special offer")];
    private readonly Dictionary<string, int> quantities = [];
    private readonly HashSet<string> saved = [];
    private static Product Item(string id, string name, string category, string unit, decimal price, decimal? original, string? badge) =>
        new(id, name, category, unit, price, "TOM", $"images/{id}.svg",
            "Carefully selected everyday goodness. This is a development fixture; prices and availability are examples.", true, original, badge, id is "tomato" or "orange"
                ? new(ByWeight: true, MinimumQuantity: 250, Step: 250, MaximumQuantity: 10000,
                    DiscountTiers: [new(1000, 5), new(2000, 10)])
                : new(DiscountTiers: [new(3, 5), new(6, 10)]));

    public Task<ProductPage> GetProductsAsync(ProductQuery query, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IEnumerable<Product> items = Products;
        if (!string.IsNullOrWhiteSpace(query.Search)) items = items.Where(p => p.Name.Contains(query.Search, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrEmpty(query.CategoryId)) items = items.Where(p => p.CategoryId == query.CategoryId);
        items = query.Collection switch
        {
            "offers" => items.Where(p => p.OriginalPrice > p.Price),
            "featured" => items.Take(4),
            "bestsellers" => items.Reverse().Take(4),
            _ => items
        };
        items = query.Sort switch { "price-asc" => items.OrderBy(p => p.Price), "price-desc" => items.OrderByDescending(p => p.Price), _ => items.OrderBy(p => p.Name) };
        var result = items.ToArray();
        var pageSize = Math.Clamp(query.PageSize, 1, 48);
        return Task.FromResult(new ProductPage(result.Skip((Math.Max(1, query.Page) - 1) * pageSize).Take(pageSize).ToArray(), result.Length));
    }
    public Task<Product> GetProductAsync(string id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Products.FirstOrDefault(p => p.Id == id) ?? throw new ApiException("محصول پیدا نشد."));
    }
    public Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken cancellationToken = default) => Result<IReadOnlyList<Category>>(Categories, cancellationToken);
    public Task<CartSnapshot> GetCartAsync(CancellationToken cancellationToken = default) => Result(Snapshot(), cancellationToken);
    public Task<CartSnapshot> AddItemAsync(CartItemRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var product = Products.FirstOrDefault(p => p.Id == request.ProductId) ?? throw new ApiException("محصول پیدا نشد.");
        if (!product.Available || request.Quantity <= 0) throw new ApiException("یک محصول موجود و تعداد درست انتخاب کنید.");
        if (!product.Purchase.IsValidQuantity(request.Quantity))
            throw new ApiException($"تعداد را بین {product.Purchase.MinimumQuantity} و {product.Purchase.MaximumQuantity} با گام {product.Purchase.Step} {(product.Purchase.ByWeight ? "گرم" : "عدد")} انتخاب کنید.");
        var next = quantities.GetValueOrDefault(product.Id) + request.Quantity;
        if (next > product.Purchase.MaximumQuantity) throw new ApiException($"حداکثر مقدار {product.Purchase.MaximumQuantity} {(product.Purchase.ByWeight ? "گرم" : "عدد")} است.");
        quantities[product.Id] = next;
        return Task.FromResult(Snapshot());
    }
    public Task<CartSnapshot> SetQuantityAsync(string lineId, int quantity, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!quantities.ContainsKey(lineId)) throw new ApiException("قلم سبد خرید معتبر نیست.");
        var product = Products.Single(p => p.Id == lineId);
        ValidateQuantity(product, quantity);
        quantities[lineId] = quantity;
        return Task.FromResult(Snapshot());
    }
    public Task<CartSnapshot> RemoveItemAsync(string lineId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        quantities.Remove(lineId);
        return Task.FromResult(Snapshot());
    }
    private static void ValidateQuantity(Product product, int quantity)
    {
        if (!product.Purchase.IsValidQuantity(quantity))
            throw new ApiException($"تعداد را بین {product.Purchase.MinimumQuantity} و {product.Purchase.MaximumQuantity} با گام {product.Purchase.Step} {(product.Purchase.ByWeight ? "گرم" : "عدد")} انتخاب کنید.");
    }
    private CartSnapshot Snapshot()
    {
        var lines = quantities.Select(q => {
            var p = Products.Single(p => p.Id == q.Key);
            var quote = p.Purchase.Quote(p.Price, q.Value);
            return new CartLine(q.Key, p, q.Value, quote.Total, quote.Discount, quote.Percent, quote.EffectiveUnitPrice);
        }).ToArray();
        var subtotal = lines.Sum(l => l.LineTotal + l.Discount);
        var discount = lines.Sum(l => l.Discount);
        return new(lines, subtotal, 0, discount, subtotal - discount, "TOM");
    }
    public Task<IReadOnlyList<Promotion>> GetPromotionsAsync(CancellationToken cancellationToken = default) =>
        Result<IReadOnlyList<Promotion>>([new("seasonal", "A little fresher. A little less.", "Discover this week's example offers on everyday favourites.", "produce")], cancellationToken);
    public Task<IReadOnlyList<Advertisement>> GetAdvertisementsAsync(int placement, string? productId = null, Guid? contentPageId = null, CancellationToken cancellationToken = default) =>
        Result<IReadOnlyList<Advertisement>>([new("demo-ad", "Demo spotlight", "Fresh picks for your week", "A development advertising fixture.", "images/avocado.svg", "offers", placement, null, null, true)], cancellationToken);
    public Task TrackImpressionAsync(string id, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task TrackClickAsync(string id, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task<IReadOnlyList<Address>> GetAddressesAsync(CancellationToken cancellationToken = default) =>
        Result<IReadOnlyList<Address>>([new("demo-home", "Example home", "Development delivery address")], cancellationToken);
    public Task<IReadOnlyList<DeliverySlot>> GetSlotsAsync(string addressId, CancellationToken cancellationToken = default) =>
        Result<IReadOnlyList<DeliverySlot>>([new("demo-morning", "Example morning · 09:00–12:00"), new("demo-evening", "Example evening · 18:00–21:00")], cancellationToken);
    public Task<IReadOnlyList<ShippingMethod>> GetShippingMethodsAsync(CancellationToken cancellationToken = default) =>
        Result<IReadOnlyList<ShippingMethod>>([new("00000000-0000-0000-0000-000000000101", "Example courier", "demo-courier", "Development delivery method", 1, 4.90m, 40m, 1), new("00000000-0000-0000-0000-000000000102", "Example pickup", "demo-pickup", "Collect from the store", 3, 0, null, 0)], cancellationToken);
    public Task<IReadOnlyList<ShippingMethod>> GetShippingMethodsForZoneAsync(string zoneId, CancellationToken cancellationToken = default) => GetShippingMethodsAsync(cancellationToken);
    public Task<IReadOnlyList<ShippingZone>> GetShippingZonesAsync(CancellationToken cancellationToken = default) =>
        Result<IReadOnlyList<ShippingZone>>([new("00000000-0000-0000-0000-000000000201", "Example zone", "demo-zone", "Development", "Example city")], cancellationToken);
    public Task<IReadOnlyList<ShippingSlot>> GetShippingSlotsAsync(string? zoneId = null, string? methodId = null, CancellationToken cancellationToken = default) =>
        Result<IReadOnlyList<ShippingSlot>>([new("00000000-0000-0000-0000-000000000301", "Morning delivery", null, "09:00:00", "12:00:00", 20), new("00000000-0000-0000-0000-000000000302", "Evening delivery", null, "18:00:00", "21:00:00", 20)], cancellationToken);
    public Task<ShippingQuote> GetShippingQuoteAsync(ShippingQuoteRequest request, CancellationToken cancellationToken = default) =>
        Result(new ShippingQuote(request.ZoneId.ToString(), request.MethodId.ToString(), request.Subtotal, request.Subtotal >= 40 ? 0 : request.MethodId.ToString().EndsWith("102") ? 0 : 4.90m), cancellationToken);
    public Task<IReadOnlyList<OrderReceipt>> GetOrdersAsync(CancellationToken cancellationToken = default) => Result<IReadOnlyList<OrderReceipt>>([], cancellationToken);
    public Task<OrderReceipt> PlaceOrderAsync(OrderRequest request, CancellationToken cancellationToken = default) =>
        Task.FromException<OrderReceipt>(new ApiException("در حالت نمایشی امکان ثبت سفارش نیست؛ ابتدا سامانهٔ سفارش تأییدشده را متصل کنید."));
    public Task<AccountSummary> GetAccountAsync(CancellationToken cancellationToken = default) =>
        Result(new AccountSummary("Demo visitor", "visitor@example.invalid"), cancellationToken);
    public Task<IReadOnlyList<Product>> GetWishlistAsync(CancellationToken cancellationToken = default) =>
        Result<IReadOnlyList<Product>>(Products.Where(p => saved.Contains(p.Id)).ToArray(), cancellationToken);
    public Task<IReadOnlyList<Product>> SetSavedAsync(string productId, bool value, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Products.Any(p => p.Id == productId)) throw new ApiException("محصول پیدا نشد.");
        if (value) saved.Add(productId); else saved.Remove(productId);
        return GetWishlistAsync(cancellationToken);
    }
    public Task<IReadOnlyList<ProductComment>> GetCommentsAsync(string productId, CancellationToken cancellationToken = default) => Result<IReadOnlyList<ProductComment>>([], cancellationToken);
    public Task AddCommentAsync(string productId, string text, CancellationToken cancellationToken = default) => Task.CompletedTask;
    private static Task<T> Result<T>(T value, CancellationToken ct) { ct.ThrowIfCancellationRequested(); return Task.FromResult(value); }
}

