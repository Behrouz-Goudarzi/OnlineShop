using OnlineShop.Shared.Kernel;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Engagement.Domain.StronglyTypeds;

namespace OnlineShop.Services.Engagement.Domain;

internal sealed class ProductComment : AggregateRoot<CommentId>
{
    private ProductComment() : base(default) { DisplayName = string.Empty; Text = string.Empty; }
    private ProductComment(CommentId id, CustomerId userId, CatalogProductId productId, string displayName, string text) : base(id)
    {
        UserId = userId; ProductId = productId; DisplayName = Guard.NotEmpty(displayName, nameof(displayName)); Text = ValidateText(text);
        CreatedAt = DateTimeOffset.UtcNow;
    }
    public CustomerId UserId { get; private set; }
    public CatalogProductId ProductId { get; private set; }
    public string DisplayName { get; private set; } = string.Empty;
    public string Text { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public bool IsApproved { get; private set; }
    public static ProductComment Create(CustomerId userId, CatalogProductId productId, string displayName, string text) => new(CommentId.New(), userId, productId, displayName, text);
    public void Moderate(bool approved) => IsApproved = approved;
    private static string ValidateText(string text) { var value = Guard.NotEmpty(text, nameof(text)); return value.Length > 2000 ? throw new ArgumentOutOfRangeException(nameof(text)) : value; }
}
