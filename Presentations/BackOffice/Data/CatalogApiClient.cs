using System.Net.Http.Json;
using System.Text.Json;

namespace BackOffice.Data;

public sealed class CatalogApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<CatalogProduct>> GetProductsAsync(string? search = null, CancellationToken ct = default)
    {
        var path = "api/admin/catalog/products?page=1&pageSize=100" + (string.IsNullOrWhiteSpace(search) ? "" : $"&search={Uri.EscapeDataString(search)}");
        var response = await http.GetFromJsonAsync<CatalogProductsResponse>(path, Json, ct) ?? new([], 0, 1, 100);
        return response.Items.Select(item => new CatalogProduct(
                item.Id, item.Name, item.Description, item.CategoryId, item.Unit, item.Price, item.Currency,
                item.ImageUrl, item.Available, item.OriginalPrice, item.Badge, item.QuantityPolicy, item.SalesUnit,
                item.SalesUnitTitle, item.PricePerUnit, item.PricePerKilogram, item.MinimumOrderQuantity,
                item.OrderIncrement, item.Status, item.StatusTitle, item.QuantityPolicy?.DiscountTiers ?? [], [], [], [], [], [], [],
                item.StockQuantity)).ToArray();
    }

    public Task<CatalogProduct?> GetProductAsync(Guid id, CancellationToken ct = default) =>
        http.GetFromJsonAsync<CatalogProduct>($"api/admin/catalog/products/{id}", Json, ct);

    public async Task CreateProductAsync(CatalogCreateProduct request, CancellationToken ct = default) =>
        await SendAsync(HttpMethod.Post, "api/catalog/products", request, ct);

    public async Task UpdateDetailsAsync(Guid id, string name, string description, CancellationToken ct = default) =>
        await SendAsync(HttpMethod.Put, $"api/catalog/products/{id}", new { name, description }, ct);

    public async Task ChangePriceAsync(Guid id, decimal price, string? reason, CancellationToken ct = default) =>
        await SendAsync(HttpMethod.Patch, $"api/catalog/products/{id}/price", new { price, reason }, ct);

    public Task ChangeCategoryAsync(Guid id, Guid? categoryId, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/catalog/products/{id}/category", new { categoryId }, ct);

    public Task ChangeWeightQuantityPolicyAsync(Guid id, int defaultWeightGrams, int weightStepGrams, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/catalog/products/{id}/weight-quantity-policy", new { defaultWeightGrams, weightStepGrams }, ct);

    public async Task ChangeDiscountTiersAsync(Guid id, IReadOnlyList<CatalogDiscountTier> tiers, CancellationToken ct = default) =>
        await SendAsync(HttpMethod.Put, $"api/catalog/products/{id}/quantity-discounts", new { tiers }, ct);

    public Task PublishAsync(Guid id, CancellationToken ct = default) => SendAsync(HttpMethod.Post, $"api/catalog/products/{id}/publish", null, ct);
    public Task ArchiveAsync(Guid id, CancellationToken ct = default) => SendAsync(HttpMethod.Post, $"api/catalog/products/{id}/archive", null, ct);

    public Task AddImageAsync(Guid id, string url, string alternativeText, bool isDefault, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, $"api/catalog/products/{id}/images", new { url, alternativeText, isDefault }, ct);

    public Task SetDefaultImageAsync(Guid id, Guid imageId, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/catalog/products/{id}/images/{imageId}/default", null, ct);

    public Task RemoveImageAsync(Guid id, Guid imageId, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Delete, $"api/catalog/products/{id}/images/{imageId}", null, ct);

    public Task AddBundleItemAsync(Guid id, Guid productId, decimal quantity, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, $"api/catalog/products/{id}/bundle-items", new { componentProductId = productId, quantity }, ct);

    public Task AddDiscountPolicyAsync(Guid id, CatalogDiscountPolicyRequest request, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, $"api/catalog/products/{id}/discount-policies", request, ct);

    public Task RemoveDiscountPolicyAsync(Guid id, Guid policyId, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Delete, $"api/catalog/products/{id}/discount-policies/{policyId}", null, ct);

    public Task ReplaceTagsAsync(Guid id, IReadOnlyList<string> tags, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/catalog/products/{id}/tags", new { tags }, ct);
    public Task AddRelatedProductAsync(Guid id, Guid relatedProductId, string kind, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, $"api/catalog/products/{id}/related-products", new { relatedProductId, kind }, ct);
    public Task RemoveRelatedProductAsync(Guid id, Guid relatedId, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Delete, $"api/catalog/products/{id}/related-products/{relatedId}", null, ct);
    public async Task<IReadOnlyList<CatalogCategory>> GetCategoriesAsync(CancellationToken ct = default) =>
        await http.GetFromJsonAsync<IReadOnlyList<CatalogCategory>>("api/admin/catalog/categories", Json, ct) ?? [];
    public Task CreateCategoryAsync(CatalogCategoryEditor category, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/catalog/categories", category, ct);
    public Task UpdateCategoryAsync(Guid id, CatalogCategoryEditor category, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/catalog/categories/{id}", category, ct);

    private async Task SendAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null) request.Content = JsonContent.Create(body, options: Json);
        using var response = await http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(await ApiErrors.ReadAsync(response, ct));
    }
}

public sealed record CatalogProductsResponse(IReadOnlyList<CatalogProductListItem> Items, int TotalCount, int Page, int PageSize);
public sealed record CatalogProductListItem(Guid Id, string Name, string CategoryId, string Unit, decimal Price, string Currency,
    string ImageUrl, string Description, bool Available, decimal? OriginalPrice, string? Badge, CatalogQuantityPolicy? QuantityPolicy,
    string SalesUnit, string SalesUnitTitle, decimal PricePerUnit, decimal? PricePerKilogram, decimal MinimumOrderQuantity,
    decimal OrderIncrement, string Status, string StatusTitle, string? DefaultImageUrl, decimal StockQuantity);
public sealed record CatalogProduct(Guid Id, string Name, string Description, string CategoryId, string Unit,
    decimal Price, string Currency, string ImageUrl, bool Available, decimal? OriginalPrice, string? Badge,
    CatalogQuantityPolicy? QuantityPolicy, string SalesUnit, string SalesUnitTitle, decimal PricePerUnit,
    decimal? PricePerKilogram, decimal MinimumOrderQuantity, decimal OrderIncrement, string Status, string StatusTitle,
    IReadOnlyList<CatalogDiscountTier> QuantityDiscounts, IReadOnlyList<CatalogImage> Images,
    IReadOnlyList<CatalogBundleItem> BundleItems, IReadOnlyList<string> Tags, IReadOnlyList<CatalogRelatedProduct> RelatedProducts,
    IReadOnlyList<CatalogPriceHistory> PriceHistory, IReadOnlyList<CatalogDiscountPolicy> DiscountPolicies, decimal StockQuantity);
public sealed record CatalogQuantityPolicy(bool ByWeight, int MinimumQuantity, int Step, int MaximumQuantity, IReadOnlyList<CatalogDiscountTier> DiscountTiers);
public sealed record CatalogDiscountTier(int MinimumQuantity, decimal Percentage);
public sealed record CatalogCreateProduct(string Name, string Description, Guid CategoryId, string SalesUnit, decimal Price,
    decimal MinimumQuantity = 1, decimal QuantityIncrement = 1, IReadOnlyList<CatalogDiscountTier>? QuantityDiscounts = null);
public sealed record CatalogImage(Guid Id, string Url, string AlternativeText, int DisplayOrder, bool IsDefault);
public sealed record CatalogBundleItem(Guid ProductId, decimal Quantity);
public sealed record CatalogRelatedProduct(Guid Id, Guid ProductId, string Kind, int DisplayOrder);
public sealed record CatalogPriceHistory(string SalesUnit, decimal PricePerUnit, DateTimeOffset EffectiveFrom, DateTimeOffset? EffectiveTo, string Reason);
public sealed record CatalogDiscountPolicy(Guid Id, string Name, string Kind, string Type, decimal Value, decimal? MinimumQuantity,
    DateTimeOffset StartsAt, DateTimeOffset? EndsAt, int Priority, bool IsStackable);
public sealed record CatalogDiscountPolicyRequest(string Name, string Kind, string Type, decimal Value,
    DateTimeOffset StartsAt, DateTimeOffset? EndsAt = null, decimal? MinimumQuantity = null, int Priority = 0, bool IsStackable = false);
public sealed record CatalogCategory(Guid Id, string Name, string Slug, string Icon, string? ImageUrl,
    string? ImageAlternativeText, string? Description, Guid? ParentId, int DisplayOrder, bool IsActive);
public sealed class CatalogCategoryEditor
{
    public CatalogCategoryEditor() { }
    public CatalogCategoryEditor(string name, string slug, string icon, string? imageUrl = null,
        string? imageAlternativeText = null, string? description = null, Guid? parentId = null,
        int displayOrder = 0, bool isActive = true)
    {
        Name = name; Slug = slug; Icon = icon; ImageUrl = imageUrl; ImageAlternativeText = imageAlternativeText;
        Description = description; ParentId = parentId; DisplayOrder = displayOrder; IsActive = isActive;
    }
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Icon { get; set; } = "grid";
    public string? ImageUrl { get; set; }
    public string? ImageAlternativeText { get; set; }
    public string? Description { get; set; }
    public Guid? ParentId { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
}
