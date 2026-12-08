using OnlineShop.Shared.Kernel;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Shared.Seedwork.Text;
using OnlineShop.Services.Catalog.Domain.Products.Entities;
using OnlineShop.Services.Catalog.Domain.Products.Enumerations;
using OnlineShop.Services.Catalog.Domain.Products.Events;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Services.Catalog.Domain.Products.ValueObjects;
using OnlineShop.Services.Catalog.Domain.Categories.StronglyTypeds;

namespace OnlineShop.Services.Catalog.Domain.Products;

internal sealed class Product : AggregateRoot<ProductId>
{
    private Product(ProductId id, string name, string description, QuantityPricingPolicy pricingPolicy, CategoryId? categoryId = null,
        IEnumerable<BundleItem>? bundleItems = null) : base(id)
    {
        Name = Guard.NotEmpty(name, nameof(name));
        Description = Guard.NotEmpty(description, nameof(description));
        PricingPolicy = pricingPolicy ?? throw new ArgumentNullException(nameof(pricingPolicy));
        CategoryId = categoryId;
        _bundleItems = bundleItems?.ToList() ?? [];
        if (pricingPolicy.SalesUnit == SalesUnit.Bundle && _bundleItems.Count == 0)
            throw new InvalidOperationException("A bundle must contain at least one item.");
        _priceHistory.Add(ProductPriceHistory.Create(pricingPolicy, DateTimeOffset.UtcNow, "Initial price"));
        Status = ProductStatus.Draft;
        // §10: the readable address starts as the name, so every product has one from the first save.
        Slug = PersianText.Slugify(Name);
        AddDomainEvent(new ProductCreatedDomainEvent(Id, DateTimeOffset.UtcNow));
    }

    // Required by persistence tools; all invariants are enforced by the factory and behavior methods.
    private Product() : base(ProductId.Empty) { Status = ProductStatus.Draft; }

    private readonly List<BundleItem> _bundleItems = [];
    private readonly List<ProductImage> _images = [];
    private readonly List<ProductBarcode> _barcodes = [];
    private readonly List<ProductPriceHistory> _priceHistory = [];
    private readonly List<DiscountPolicy> _discountPolicies = [];
    private readonly List<ProductTag> _tags = [];
    private readonly List<RelatedProduct> _relatedProducts = [];

    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public QuantityPricingPolicy PricingPolicy { get; private set; } = null!;
    /// <summary>Category aggregate reference; deliberately no navigation or database FK coupling.</summary>
    public CategoryId? CategoryId { get; private set; }
    public SalesUnit SalesUnit => PricingPolicy.SalesUnit;
    public IReadOnlyCollection<BundleItem> BundleItems => _bundleItems.AsReadOnly();
    public IReadOnlyCollection<ProductImage> Images => _images.AsReadOnly();
    public IReadOnlyCollection<ProductBarcode> Barcodes => _barcodes.AsReadOnly();
    public ProductImage? DefaultImage => _images.FirstOrDefault(image => image.IsDefault);
    public IReadOnlyCollection<ProductPriceHistory> PriceHistory => _priceHistory.AsReadOnly();
    public IReadOnlyCollection<DiscountPolicy> DiscountPolicies => _discountPolicies.AsReadOnly();
    public IReadOnlyCollection<ProductTag> Tags => _tags.AsReadOnly();
    public IReadOnlyCollection<RelatedProduct> RelatedProducts => _relatedProducts.AsReadOnly();
    public ProductStatus Status { get; private set; }

    /// <summary>
    /// D-06: food, perishable, hygiene and personalised goods are not returnable for a change of
    /// mind; they come back only when defective, wrong or damaged. The flag is copied onto the order
    /// line at purchase time, so later catalog edits never change an existing order's policy.
    /// </summary>
    public bool NonReturnable { get; private set; }

    public void SetReturnPolicy(bool nonReturnable) => NonReturnable = nonReturnable;

    public Guid AddBarcode(ProductBarcode barcode)
    {
        EnsureEditable();
        ArgumentNullException.ThrowIfNull(barcode);
        if (barcode.ProductId != Id) throw new ArgumentException("Barcode must belong to this product.", nameof(barcode));
        if (_barcodes.Any(item => string.Equals(item.Code, barcode.Code, StringComparison.Ordinal)))
            throw new InvalidOperationException("Barcode is already assigned to this product.");
        _barcodes.Add(barcode);
        return barcode.Id;
    }

    public void RemoveBarcode(Guid barcodeId)
    {
        EnsureEditable();
        if (_barcodes.RemoveAll(item => item.Id == barcodeId) == 0)
            throw new InvalidOperationException("Barcode was not found on this product.");
    }

    /// <summary>
    /// §10: the readable part of a product link. It is derived from the name when the product is
    /// created, so two spellings of the same Persian word never become two different addresses.
    /// </summary>
    public string Slug { get; private set; } = string.Empty;

    /// <summary>§10: the stock-keeping unit. Unique across the catalogue, compared normalized.</summary>
    public string? Sku { get; private set; }

    /// <summary>§10: the maker or the packer, a filter and a structured-data field.</summary>
    public string? Brand { get; private set; }

    /// <summary>§10: the title a search engine shows instead of the product name.</summary>
    public string? SeoTitle { get; private set; }

    /// <summary>§10: the meta description.</summary>
    public string? SeoDescription { get; private set; }

    /// <summary>§10: an explicit canonical URL when the product is syndicated from elsewhere.</summary>
    public string? CanonicalUrl { get; private set; }

    private readonly List<ProductSlugHistory> _slugHistory = [];
    /// <summary>§10: every slug this product used to answer to, so an old link still resolves.</summary>
    public IReadOnlyCollection<ProductSlugHistory> SlugHistory => _slugHistory.AsReadOnly();

    /// <summary>§10: the catalogue facts that only exist for search engines and filtering.</summary>
    public void SetMerchandising(string? sku, string? brand, string? seoTitle, string? seoDescription,
        string? canonicalUrl)
    {
        EnsureEditable();
        Sku = Optional(sku, 64);
        Brand = Optional(brand, 120);
        SeoTitle = Optional(seoTitle, 200);
        SeoDescription = Optional(seoDescription, 400);
        CanonicalUrl = Optional(canonicalUrl, 400);
    }

    /// <summary>
    /// §10: changing the address retires the old one into the history instead of breaking the link.
    /// The endpoint that writes the slug checks uniqueness; the model only keeps the trail.
    /// </summary>
    public void RenameSlug(string slug, DateTimeOffset at)
    {
        EnsureEditable();
        var next = PersianText.Slugify(slug);
        if (string.Equals(next, Slug, StringComparison.Ordinal)) return;
        if (!string.IsNullOrEmpty(Slug)) _slugHistory.Add(ProductSlugHistory.Create(Id, Slug, at));
        Slug = next;
    }

    /// <summary>§10: fills an address for a product that predates the slug column. Never retires one.</summary>
    internal void SetSlugFromName()
    {
        if (!string.IsNullOrEmpty(Slug)) return;
        Slug = PersianText.Slugify(Name);
    }

    private static string? Optional(string? value, int max) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().Length > max ? value.Trim()[..max] : value.Trim();

    public static Product Create(
        string name,
        string description,
        decimal pricePerKilogram,
        decimal minimumOrderGrams = 100,
        decimal orderIncrementGrams = 100,
        CategoryId? categoryId = null) =>
        new(ProductId.New(), name, description,
            QuantityPricingPolicy.ByWeight(pricePerKilogram, minimumOrderGrams, orderIncrementGrams), categoryId);

    public static Product CreatePackaged(
        string name,
        string description,
        decimal pricePerPackage,
        IEnumerable<QuantityDiscountTier>? discountTiers = null, CategoryId? categoryId = null) =>
        new(ProductId.New(), name, description,
            QuantityPricingPolicy.ByUnit(SalesUnit.Package, pricePerPackage, discountTiers: discountTiers), categoryId);

    public static Product CreateByPiece(
        string name,
        string description,
        decimal pricePerPiece,
        IEnumerable<QuantityDiscountTier>? discountTiers = null, CategoryId? categoryId = null) =>
        new(ProductId.New(), name, description,
            QuantityPricingPolicy.ByUnit(SalesUnit.Piece, pricePerPiece, discountTiers: discountTiers), categoryId);

    public static Product CreateBundle(
        string name,
        string description,
        decimal pricePerBundle,
        IEnumerable<BundleItem> items,
        IEnumerable<QuantityDiscountTier>? discountTiers = null, CategoryId? categoryId = null) =>
        new(ProductId.New(), name, description,
            QuantityPricingPolicy.ByBundle(pricePerBundle, discountTiers), categoryId, items);

    public void UpdateDetails(string name, string description)
    {
        EnsureEditable();
        Name = Guard.NotEmpty(name, nameof(name));
        Description = Guard.NotEmpty(description, nameof(description));
    }

    public void ChangeCategory(CategoryId categoryId)
    {
        EnsureEditable();
        if (categoryId.IsEmpty) throw new ArgumentException("A product category is required.", nameof(categoryId));
        CategoryId = categoryId;
    }

    public void RemoveCategory()
    {
        EnsureEditable();
        CategoryId = null;
    }

    public void ChangePricePerKilogram(decimal pricePerKilogram)
    {
        EnsureEditable();
        if (SalesUnit != SalesUnit.Gram)
            throw new InvalidOperationException("This product is not sold by weight.");

        ChangePrice(pricePerKilogram);
    }

    public void ChangeWeightQuantityPolicy(int defaultWeightGrams, int weightStepGrams)
    {
        EnsureEditable();
        if (SalesUnit != SalesUnit.Gram)
            throw new InvalidOperationException("Weight quantities can only be changed for products sold by weight.");

        PricingPolicy = QuantityPricingPolicy.ByWeight(PricingPolicy.PricePerKilogram,
            defaultWeightGrams, weightStepGrams, PricingPolicy.DiscountTiers);
    }

    public void ChangePrice(decimal price, string reason = "Price changed", DateTimeOffset? effectiveFrom = null)
    {
        EnsureEditable();
        var changedAt = effectiveFrom ?? DateTimeOffset.UtcNow;
        var currentPrice = _priceHistory.LastOrDefault(history => history.IsCurrent);
        var nextPolicy = SalesUnit == SalesUnit.Gram
            ? QuantityPricingPolicy.ByWeight(price, PricingPolicy.MinimumOrderQuantity,
                PricingPolicy.OrderIncrement, PricingPolicy.DiscountTiers)
            : SalesUnit == SalesUnit.Bundle
                ? QuantityPricingPolicy.ByBundle(price, PricingPolicy.DiscountTiers)
                : QuantityPricingPolicy.ByUnit(SalesUnit, price, PricingPolicy.MinimumOrderQuantity,
                    PricingPolicy.OrderIncrement, PricingPolicy.DiscountTiers);
        var nextHistory = ProductPriceHistory.Create(nextPolicy, changedAt, reason);

        currentPrice?.Close(changedAt);
        PricingPolicy = nextPolicy;
        _priceHistory.Add(nextHistory);
    }

    public void ChangeDiscountTiers(IEnumerable<QuantityDiscountTier> discountTiers)
    {
        EnsureEditable();
        var tiers = discountTiers ?? throw new ArgumentNullException(nameof(discountTiers));
        PricingPolicy = SalesUnit == SalesUnit.Gram
            ? QuantityPricingPolicy.ByWeight(PricingPolicy.PricePerKilogram,
                PricingPolicy.MinimumOrderQuantity, PricingPolicy.OrderIncrement, tiers)
            : SalesUnit == SalesUnit.Bundle
                ? QuantityPricingPolicy.ByBundle(PricingPolicy.PricePerUnit, tiers)
                : QuantityPricingPolicy.ByUnit(SalesUnit, PricingPolicy.PricePerUnit,
                    PricingPolicy.MinimumOrderQuantity, PricingPolicy.OrderIncrement, tiers);
    }

    public decimal CalculateBasePrice(decimal quantity) => PricingPolicy.PriceFor(quantity);

    public decimal CalculatePrice(decimal quantity) => CalculatePrice(quantity, DateTimeOffset.UtcNow);

    public decimal CalculatePrice(decimal quantity, DateTimeOffset at)
    {
        var amount = PricingPolicy.PriceFor(quantity);
        var activePolicies = _discountPolicies
            .Where(policy => policy.IsActiveAt(at, quantity))
            .OrderByDescending(policy => policy.Priority)
            .ToList();

        var selectedNonStackable = activePolicies.FirstOrDefault(policy => !policy.IsStackable);
        if (selectedNonStackable is not null)
            return decimal.Round(selectedNonStackable.Apply(amount), 2, MidpointRounding.AwayFromZero);

        foreach (var policy in activePolicies)
            amount = policy.Apply(amount);

        return decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
    }

    public DiscountPolicyId AddDiscountPolicy(string name, DiscountPolicyKind kind, DiscountType type,
        decimal value, DateTimeOffset startsAt, DateTimeOffset? endsAt = null,
        decimal? minimumQuantity = null, int priority = 0, bool isStackable = false)
    {
        EnsureEditable();
        var policy = DiscountPolicy.Create(name, kind, type, value, startsAt, endsAt,
            minimumQuantity, priority, isStackable);
        _discountPolicies.Add(policy);
        return policy.Id;
    }

    public void RemoveDiscountPolicy(DiscountPolicyId policyId)
    {
        EnsureEditable();
        var policy = _discountPolicies.FirstOrDefault(item => item.Id == policyId)
            ?? throw new InvalidOperationException("The specified discount policy does not exist.");
        _discountPolicies.Remove(policy);
    }

    public void AddBundleItem(ProductId productId, decimal quantity)
    {
        EnsureEditable();
        if (SalesUnit != SalesUnit.Bundle)
            throw new InvalidOperationException("Only bundle products can contain bundle items.");

        _bundleItems.Add(BundleItem.Create(productId, quantity));
    }

    public void AddTag(string tag)
    {
        EnsureEditable();
        var normalized = ProductTag.Create(tag);
        if (_tags.Contains(normalized)) return;
        if (_tags.Count >= 20) throw new InvalidOperationException("A product cannot have more than 20 tags.");
        _tags.Add(normalized);
    }

    public void RemoveTag(string tag)
    {
        EnsureEditable();
        var normalized = ProductTag.Create(tag);
        _tags.RemoveAll(item => item.Equals(normalized));
    }

    public void ReplaceTags(IEnumerable<string> tags)
    {
        EnsureEditable();
        var normalized = (tags ?? throw new ArgumentNullException(nameof(tags)))
            .Select(ProductTag.Create).Distinct().ToArray();
        if (normalized.Length > 20) throw new InvalidOperationException("A product cannot have more than 20 tags.");
        _tags.Clear();
        _tags.AddRange(normalized);
    }

    public Guid AddRelatedProduct(ProductId relatedProductId, RelatedProductKind kind, int? displayOrder = null)
    {
        EnsureEditable();
        if (relatedProductId == Id) throw new InvalidOperationException("A product cannot be related to itself.");
        if (_relatedProducts.Any(item => item.ProductId == relatedProductId && item.Kind == kind))
            throw new InvalidOperationException("This related product already exists for the selected relationship kind.");
        if (_relatedProducts.Count >= 24) throw new InvalidOperationException("A product cannot have more than 24 curated related products.");
        var related = RelatedProduct.Create(relatedProductId, kind, displayOrder ?? _relatedProducts.Count);
        _relatedProducts.Add(related);
        return related.Id;
    }

    public void RemoveRelatedProduct(Guid relatedProductId)
    {
        EnsureEditable();
        if (_relatedProducts.RemoveAll(item => item.Id == relatedProductId) == 0)
            throw new InvalidOperationException("The specified related product does not exist.");
        ReorderRelatedProducts();
    }

    public void ChangeRelatedProductOrder(Guid relatedProductId, int displayOrder)
    {
        EnsureEditable();
        var related = _relatedProducts.FirstOrDefault(item => item.Id == relatedProductId)
            ?? throw new InvalidOperationException("The specified related product does not exist.");
        related.ChangeDisplayOrder(displayOrder);
    }

    public ProductImageId AddImage(string url, string? alternativeText = null, bool isDefault = false)
    {
        EnsureEditable();

        var image = ProductImage.Create(
            url,
            string.IsNullOrWhiteSpace(alternativeText) ? Name : alternativeText,
            _images.Count,
            isDefault || _images.Count == 0);

        if (image.IsDefault)
            ClearDefaultImage();

        _images.Add(image);
        return image.Id;
    }

    public void SetDefaultImage(ProductImageId imageId)
    {
        EnsureEditable();
        var image = FindImage(imageId);
        ClearDefaultImage();
        image.MarkAsDefault();
    }

    public void RemoveImage(ProductImageId imageId)
    {
        EnsureEditable();
        var image = FindImage(imageId);
        var wasDefault = image.IsDefault;
        _images.Remove(image);

        for (var index = 0; index < _images.Count; index++)
            _images[index].ChangeDisplayOrder(index);

        if (wasDefault && _images.Count > 0)
            _images[0].MarkAsDefault();
    }

    private ProductImage FindImage(ProductImageId imageId) =>
        _images.FirstOrDefault(image => image.Id == imageId)
        ?? throw new InvalidOperationException("The specified product image does not exist.");

    private void ClearDefaultImage()
    {
        foreach (var image in _images)
            image.ClearDefault();
    }

    private void ReorderRelatedProducts()
    {
        foreach (var item in _relatedProducts.OrderBy(item => item.DisplayOrder).ThenBy(item => item.Id).Select((item, index) => (item, index)))
            item.item.ChangeDisplayOrder(item.index);
    }

    public void Publish()
    {
        if (Status == ProductStatus.Archived)
            throw new InvalidOperationException("An archived product cannot be published.");
        if (string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(Description))
            throw new InvalidOperationException("A product needs a name and description before publication.");
        if (CategoryId is null || CategoryId.Value.IsEmpty)
            throw new InvalidOperationException("A product must belong to a category before publication.");
        if (PricingPolicy.PricePerUnit <= 0 || PricingPolicy.MinimumOrderQuantity <= 0 || PricingPolicy.OrderIncrement <= 0)
            throw new InvalidOperationException("A product needs a valid price and order quantity policy before publication.");
        if (!_images.Any(image => image.IsDefault && !string.IsNullOrWhiteSpace(image.AlternativeText)))
            throw new InvalidOperationException("A product needs a default image with alternative text before publication.");
        if (SalesUnit == SalesUnit.Bundle && _bundleItems.Count == 0)
            throw new InvalidOperationException("A bundle must contain at least one item before publication.");

        Status = ProductStatus.Published;
    }

    public void Archive() => Status = ProductStatus.Archived;

    private void EnsureEditable()
    {
        if (Status == ProductStatus.Archived)
            throw new InvalidOperationException("An archived product cannot be edited.");
    }
}
