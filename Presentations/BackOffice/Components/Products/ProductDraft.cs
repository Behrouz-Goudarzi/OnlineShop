using BackOffice.Data;

namespace BackOffice.Components.Products;

/// <summary>
/// Editable copy of one product for the admin editor, plus the rules that decide whether it can be published.
/// The rules mirror the catalog service so the admin sees the blocking item before pressing publish.
/// </summary>
public sealed class ProductDraft
{
    public Guid? Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string CategoryId { get; set; } = "";
    public string SalesUnit { get; set; } = "Piece";
    public decimal Price { get; set; }
    public decimal MinimumQuantity { get; set; } = 100;
    public decimal QuantityIncrement { get; set; } = 100;
    public List<CatalogDiscountTier> Tiers { get; } = [];

    /// <summary>Picture uploaded during this editing session; it is attached to the product when the draft is saved.</summary>
    public string? ImageUrl { get; set; }
    public string? ImageAlternativeText { get; set; }

    public IReadOnlyList<CatalogImage> Images { get; set; } = [];
    public int BundleItemCount { get; set; }
    public string Status { get; set; } = "Draft";

    public bool IsNew => Id is null;
    public bool ByWeight => SalesUnit == "Gram";
    public bool IsArchived => Status == "Archived";

    public static ProductDraft CreateNew() => new();

    public static ProductDraft From(CatalogProduct product)
    {
        var draft = new ProductDraft
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            CategoryId = product.CategoryId,
            SalesUnit = product.SalesUnit,
            // Weighed goods are edited as a price per kilogram, the number the customer sees on the shelf.
            Price = product.PricePerKilogram ?? product.Price,
            MinimumQuantity = product.MinimumOrderQuantity,
            QuantityIncrement = product.OrderIncrement,
            Images = product.Images,
            BundleItemCount = product.BundleItems.Count,
            Status = product.Status
        };
        draft.Tiers.AddRange(product.QuantityDiscounts);
        return draft;
    }

    public IReadOnlyList<PublishRequirement> EvaluatePublish(IReadOnlyList<CatalogCategory> categories)
    {
        var category = categories.FirstOrDefault(item => item.Id.ToString() == CategoryId);
        var defaultImage = Images.FirstOrDefault(image => image.IsDefault);
        var draftImageReady = !string.IsNullOrWhiteSpace(ImageUrl) && !string.IsNullOrWhiteSpace(ImageAlternativeText);
        var existingImageReady = defaultImage is not null && !string.IsNullOrWhiteSpace(defaultImage.AlternativeText);
        var weightReady = !ByWeight ||
            (MinimumQuantity > 0 && MinimumQuantity == decimal.Truncate(MinimumQuantity) &&
             QuantityIncrement > 0 && QuantityIncrement == decimal.Truncate(QuantityIncrement) &&
             MinimumQuantity + QuantityIncrement <= 100000);

        return
        [
            new("نام و توضیحات", !string.IsNullOrWhiteSpace(Name) && !string.IsNullOrWhiteSpace(Description),
                "نام و توضیح کوتاه محصول را کامل کنید."),
            new("دستهٔ فعال", category is { IsActive: true },
                category is null ? "دسته‌ای انتخاب نشده است." : "این دسته غیرفعال است؛ از بخش دسته‌بندی فعالش کنید."),
            new("قیمت معتبر", Price > 0, "قیمت باید بزرگ‌تر از صفر باشد."),
            new("وزن و گام سفارش", weightReady,
                "وزن پیش‌فرض و گام باید گرم صحیح باشند و مجموعشان از ۱۰۰۰۰۰ گرم بیشتر نشود."),
            new("تصویر اصلی با متن جایگزین", draftImageReady || existingImageReady,
                "یک تصویر بارگذاری کنید و متن جایگزین بنویسید؛ تصویر بدون متن جایگزین برای سئو و انتشار پذیرفته نمی‌شود."),
            new("اقلام پکیج", SalesUnit != "Bundle" || BundleItemCount > 0,
                "پکیج باید حداقل یک قلم داشته باشد. ابتدا محصول را ذخیره کنید و بعد اقلام را اضافه کنید.")
        ];
    }

    /// <summary>Client-side guards that keep a round trip and a half-saved product out of the common path.</summary>
    public string? Validate()
    {
        if (string.IsNullOrWhiteSpace(Name)) return "نام محصول را وارد کنید.";
        if (string.IsNullOrWhiteSpace(Description)) return "توضیحات محصول را وارد کنید.";
        if (!Guid.TryParse(CategoryId, out _)) return "دستهٔ محصول را انتخاب کنید.";
        if (Price <= 0) return "قیمت باید بزرگ‌تر از صفر باشد.";
        if (ByWeight && (MinimumQuantity <= 0 || MinimumQuantity != decimal.Truncate(MinimumQuantity) ||
                         QuantityIncrement <= 0 || QuantityIncrement != decimal.Truncate(QuantityIncrement) ||
                         MinimumQuantity + QuantityIncrement > 100000))
            return "وزن پیش‌فرض و گام باید گرم صحیح و مثبت باشند و مجموعشان از ۱۰۰۰۰۰ گرم بیشتر نشود.";
        if (!string.IsNullOrWhiteSpace(ImageUrl) && string.IsNullOrWhiteSpace(ImageAlternativeText))
            return "برای تصویر بارگذاری‌شده متن جایگزین بنویسید.";
        return null;
    }
}

public sealed record PublishRequirement(string Label, bool Ready, string Hint);
