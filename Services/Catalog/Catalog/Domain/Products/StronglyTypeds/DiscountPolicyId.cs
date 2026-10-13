using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;

internal readonly record struct DiscountPolicyId(Guid Value) : IStronglyTypedId<Guid>, IComparable<DiscountPolicyId>
{
    public static DiscountPolicyId New() => new(Guid.NewGuid());
    public int CompareTo(DiscountPolicyId other) => Value.CompareTo(other.Value);
    public static explicit operator Guid(DiscountPolicyId id) => id.Value;
    public static explicit operator DiscountPolicyId(Guid value) => new(value);
}
