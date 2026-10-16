using OnlineShop.Shared.Kernel;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Catalog.Domain.Categories.Events;
using OnlineShop.Services.Catalog.Domain.Categories.StronglyTypeds;
using OnlineShop.Services.Catalog.Domain.Categories.ValueObjects;

namespace OnlineShop.Services.Catalog.Domain.Categories;

/// <summary>
/// Catalog navigation aggregate. A category owns its public metadata and placement;
/// relationships between products and categories belong to their application/persistence boundary.
/// </summary>
internal sealed class Category : AggregateRoot<CategoryId>
{
    private Category(CategoryId id, string name, CategorySlug slug, CategoryIcon icon, CategoryImage? image,
        string? description, CategoryId? parentId, int displayOrder) : base(id)
    {
        Name = ValidateName(name);
        Slug = slug;
        Icon = icon;
        Image = image;
        Description = NormalizeDescription(description);
        ParentId = parentId;
        DisplayOrder = ValidateDisplayOrder(displayOrder);
        IsActive = true;
        AddDomainEvent(new CategoryCreatedDomainEvent(Id, DateTimeOffset.UtcNow));
    }

    // Required by EF persistence. All invariants are applied by factory and behavior methods.
    private Category() : base(CategoryId.Empty) { Name = string.Empty; Slug = null!; Icon = null!; }

    public string Name { get; private set; }
    public CategorySlug Slug { get; private set; }
    public CategoryIcon Icon { get; private set; }
    public CategoryImage? Image { get; private set; }
    public string? Description { get; private set; }
    public CategoryId? ParentId { get; private set; }
    public int DisplayOrder { get; private set; }
    public bool IsActive { get; private set; }

    public static Category Create(string name, string slug, string icon, string? imageUrl = null,
        string? imageAlternativeText = null, string? description = null, CategoryId? parentId = null,
        int displayOrder = 0) =>
        new(CategoryId.New(), name, CategorySlug.Create(slug), CategoryIcon.Create(icon),
            CreateImage(imageUrl, imageAlternativeText, name), description, parentId, displayOrder);

    public void Rename(string name) => Name = ValidateName(name);
    public void ChangeDescription(string? description) => Description = NormalizeDescription(description);
    public void ChangeSlug(string slug) => Slug = CategorySlug.Create(slug);
    public void ChangeIcon(string icon) => Icon = CategoryIcon.Create(icon);
    public void SetImage(string url, string? alternativeText = null) =>
        Image = CategoryImage.Create(url, alternativeText ?? Name);
    public void RemoveImage() => Image = null;
    public void ChangeDisplayOrder(int displayOrder) => DisplayOrder = ValidateDisplayOrder(displayOrder);

    public void MoveTo(CategoryId? parentId)
    {
        if (parentId is { } value && value == Id)
            throw new InvalidOperationException("A category cannot be its own parent.");
        ParentId = parentId;
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;

    private static string ValidateName(string name)
    {
        var result = Guard.NotEmpty(name, nameof(name));
        if (result.Length > 160)
            throw new ArgumentOutOfRangeException(nameof(name), "Category name cannot exceed 160 characters.");
        return result;
    }

    private static string? NormalizeDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description)) return null;
        var result = description.Trim();
        if (result.Length > 1000)
            throw new ArgumentOutOfRangeException(nameof(description), "Category description cannot exceed 1000 characters.");
        return result;
    }

    private static int ValidateDisplayOrder(int displayOrder)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(displayOrder);
        return displayOrder;
    }

    private static CategoryImage? CreateImage(string? url, string? alternativeText, string categoryName) =>
        string.IsNullOrWhiteSpace(url) ? null : CategoryImage.Create(url, alternativeText ?? categoryName);
}
