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
        // تحویل حضوری همیشه رایگان است؛ هزینه و آستانهٔ رایگان‌شدن فقط برای ارسال معنا دارد.
        if (DeliveryType == DeliveryType.Pickup) return 0;
        return FreeOverAmount.HasValue && subtotal >= FreeOverAmount.Value ? 0 : BaseFee;
    }

    public void Activate() => Active = true;
    public void Deactivate() => Active = false;

    private void Apply(string name, string code, string? description, DeliveryType deliveryType,
        decimal baseFee, decimal? freeOverAmount, int estimatedDays, int sortOrder)
    {
        var normalizedName = Guard.Required(name, 120, "نام روش ارسال");
        var normalizedCode = Guard.Required(code, 50, "کد روش ارسال");
        var normalizedDescription = Guard.Optional(description, 1000, "توضیح روش ارسال");
        if (!Enum.IsDefined(deliveryType)) throw new ArgumentOutOfRangeException(nameof(deliveryType));
        Guard.NotNegative(baseFee, "هزینهٔ پایه");
        if (freeOverAmount is { } threshold) Guard.NotNegative(threshold, "مبلغ رایگان‌شدن");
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
}
