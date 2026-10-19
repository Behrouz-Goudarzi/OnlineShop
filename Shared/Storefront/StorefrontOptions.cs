namespace OnlineShop.Storefront;

public sealed class StorefrontOptions
{
    public string? BaseUrl { get; set; }
    public int TimeoutSeconds { get; set; } = 20;
    public string BrandName { get; set; } = "Storefront";
    public ApiEndpoints Endpoints { get; set; } = new();
}

public sealed class ApiEndpoints
{
    public string Products { get; set; } = "api/catalog/products";
    public string Categories { get; set; } = "api/catalog/categories";
    public string Cart { get; set; } = "api/cart";
    public string Promotions { get; set; } = "api/promotions";
    public string Addresses { get; set; } = "api/addresses";
    public string DeliverySlots { get; set; } = "api/delivery/slots";
    public string Orders { get; set; } = "api/orders";
    public string Account { get; set; } = "api/auth/me";
    public string Wishlist { get; set; } = "api/wishlist";
    public string Advertising { get; set; } = "api/advertising/placements";
    public string Shipping { get; set; } = "api/shipping";
}
