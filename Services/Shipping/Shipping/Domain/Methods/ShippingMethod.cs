using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Shipping.Domain;

namespace OnlineShop.Services.Shipping.Domain.Methods;

internal sealed class ShippingMethod : AggregateRoot<Guid>
{
    private ShippingMethod() : base(default) { }

    private ShippingMethod(string name, string code, string? description, DeliveryType deliveryType,
        decimal baseFee, decimal? freeOverAmount, int estimatedDays, int sortOrder)
        : base(Guid.NewGuid())
    {
        Apply(name, code, description, deliveryType, baseFee, freeOverAmount, estimatedDays, sortOrder);
        Active = true;
    }

    public string Name { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public DeliveryType DeliveryType { get; private set; }
    public decimal BaseFee { get; private set; }
    public decimal? FreeOverAmount { get; private set; }
    public int EstimatedDays { get; private set; }
    public bool Active { get; private set; }
    public int SortOrder { get; private set; }

    public static ShippingMethod Create(string name, string code, string? description, DeliveryType deliveryType,
        decimal baseFee, decimal? freeOverAmount, int estimatedDays, int sortOrder) =>
        new(name, code, description, deliveryType, baseFee, freeOverAmount, estimatedDays, sortOrder);

    public void Update(string name, string code, string? description, DeliveryType deliveryType,
        decimal baseFee, decimal? freeOverAmount, int estimatedDays, int sortOrder) =>
        Apply(name, code, description, deliveryType, baseFee, freeOverAmount, estimatedDays, sortOrder);

    public decimal CalculateFee(decimal subtotal)
    {
        if (subtotal < 0) throw new ArgumentOutOfRangeException(nameof(subtotal));
        return FreeOverAmount.HasValue && subtotal >= FreeOverAmount.Value ? 0 : BaseFee;
    }

    public void Activate() => Active = true;
    public void Deactivate() => Active = false;

    private void Apply(string name, string code, string? description, DeliveryType deliveryType,
        decimal baseFee, decimal? freeOverAmount, int estimatedDays, int sortOrder)
    {
        var normalizedName = Required(name, 120, "shipping method name");
        var normalizedCode = Required(code, 50, "shipping method code");
        var normalizedDescription = Normalize(description, 1000, "shipping method description");
        if (!Enum.IsDefined(deliveryType)) throw new ArgumentOutOfRangeException(nameof(deliveryType));
        if (baseFee < 0) throw new ArgumentOutOfRangeException(nameof(baseFee));
        if (freeOverAmount is < 0) throw new ArgumentOutOfRangeException(nameof(freeOverAmount));
        if (estimatedDays < 0) throw new ArgumentOutOfRangeException(nameof(estimatedDays));

        Name = normalizedName;
        Code = normalizedCode;
        Description = normalizedDescription;
        DeliveryType = deliveryType;
        BaseFee = baseFee;
        FreeOverAmount = freeOverAmount;
        EstimatedDays = estimatedDays;
        SortOrder = sortOrder;
    }

    private static string Required(string value, int maxLength, string field)
    {
        var normalized = value?.Trim();
        return !string.IsNullOrEmpty(normalized) && normalized.Length <= maxLength
            ? normalized
            : throw new ArgumentException($"The {field} is invalid.", field);
    }

    private static string? Normalize(string? value, int maxLength, string field)
    {
        var normalized = value?.Trim();
        if (string.IsNullOrEmpty(normalized)) return null;
        return normalized.Length <= maxLength
            ? normalized
            : throw new ArgumentException($"The {field} is too long.", field);
    }
}
