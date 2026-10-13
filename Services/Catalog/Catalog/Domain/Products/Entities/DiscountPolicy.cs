using OnlineShop.Shared.Kernel;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Catalog.Domain.Products.Enumerations;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;

namespace OnlineShop.Services.Catalog.Domain.Products.Entities;

internal sealed class DiscountPolicy : Entity<DiscountPolicyId>
{
    private DiscountPolicy(DiscountPolicyId id, string name, DiscountPolicyKind kind, DiscountType type,
        decimal value, decimal? minimumQuantity, DateTimeOffset startsAt, DateTimeOffset? endsAt,
        int priority, bool isStackable) : base(id)
    {
        Name = Guard.NotEmpty(name, nameof(name));
        Kind = kind;
        Type = type;
        Value = type == DiscountType.Percentage
            ? value is >= 0 and <= 100 ? value : throw new ArgumentOutOfRangeException(nameof(value))
            : Guard.Positive(value, nameof(value));
        MinimumQuantity = minimumQuantity is null ? null : Guard.Positive(minimumQuantity.Value, nameof(minimumQuantity));
        if (endsAt is not null && endsAt <= startsAt)
            throw new ArgumentException("Discount end must be after its start.", nameof(endsAt));
        StartsAt = startsAt;
        EndsAt = endsAt;
        Priority = priority;
        IsStackable = isStackable;
    }

    public string Name { get; }
    public DiscountPolicyKind Kind { get; }
    public DiscountType Type { get; }
    public decimal Value { get; }
    public decimal? MinimumQuantity { get; }
    public DateTimeOffset StartsAt { get; }
    public DateTimeOffset? EndsAt { get; }
    public int Priority { get; }
    public bool IsStackable { get; }

    internal static DiscountPolicy Create(string name, DiscountPolicyKind kind, DiscountType type,
        decimal value, DateTimeOffset startsAt, DateTimeOffset? endsAt = null,
        decimal? minimumQuantity = null, int priority = 0, bool isStackable = false) =>
        new(DiscountPolicyId.New(), name, kind, type, value, minimumQuantity, startsAt, endsAt, priority, isStackable);

    internal bool IsActiveAt(DateTimeOffset at, decimal quantity) =>
        at >= StartsAt && (EndsAt is null || at < EndsAt) &&
        (MinimumQuantity is null || quantity >= MinimumQuantity);

    internal decimal Apply(decimal amount) => Math.Max(0, Type == DiscountType.Percentage
        ? amount * (1 - Value / 100)
        : amount - Value);
}
