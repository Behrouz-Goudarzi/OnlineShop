namespace OnlineShop.Services.Shipping.Domain;

public enum DeliveryType { Courier = 1, Post = 2, Pickup = 3 }

public sealed class ShippingMethod
{
    private ShippingMethod() { Name = Code = string.Empty; }
    private ShippingMethod(Guid id, string name, string code, string? description, DeliveryType deliveryType, decimal baseFee, decimal? freeOverAmount, int estimatedDays, int sortOrder)
    { Id = id; Update(name, code, description, deliveryType, baseFee, freeOverAmount, estimatedDays, sortOrder); Active = true; }
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public DeliveryType DeliveryType { get; private set; }
    public decimal BaseFee { get; private set; }
    public decimal? FreeOverAmount { get; private set; }
    public int EstimatedDays { get; private set; }
    public bool Active { get; private set; }
    public int SortOrder { get; private set; }
    public static ShippingMethod Create(string name, string code, string? description, DeliveryType deliveryType, decimal baseFee, decimal? freeOverAmount, int estimatedDays, int sortOrder) => new(Guid.NewGuid(), name, code, description, deliveryType, baseFee, freeOverAmount, estimatedDays, sortOrder);
    public void Update(string name, string code, string? description, DeliveryType deliveryType, decimal baseFee, decimal? freeOverAmount, int estimatedDays, int sortOrder)
    { Name = Required(name, 120); Code = Required(code, 50); Description = Normalize(description, 1000); DeliveryType = deliveryType; BaseFee = Positive(baseFee); FreeOverAmount = freeOverAmount is null ? null : Positive(freeOverAmount.Value); EstimatedDays = estimatedDays >= 0 ? estimatedDays : throw new ArgumentOutOfRangeException(nameof(estimatedDays)); SortOrder = sortOrder; }
    public void Activate() => Active = true;
    public void Deactivate() => Active = false;
    private static string Required(string value, int max) => !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= max ? value.Trim() : throw new ArgumentException("A required shipping value is invalid.");
    private static string? Normalize(string? value, int max) => string.IsNullOrWhiteSpace(value) ? null : value.Trim().Length <= max ? value.Trim() : throw new ArgumentException("A shipping description is too long.");
    private static decimal Positive(decimal value) => value >= 0 ? value : throw new ArgumentOutOfRangeException(nameof(value));
}

public sealed class ShippingZone
{
    private ShippingZone() { Name = Code = string.Empty; }
    private ShippingZone(Guid id, string name, string code, string? province, string? city) { Id = id; Update(name, code, province, city); Active = true; }
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;
    public string? Province { get; private set; }
    public string? City { get; private set; }
    public bool Active { get; private set; }
    public static ShippingZone Create(string name, string code, string? province, string? city) => new(Guid.NewGuid(), name, code, province, city);
    public void Update(string name, string code, string? province, string? city) { Name = Required(name, 120); Code = Required(code, 50); Province = Normalize(province, 120); City = Normalize(city, 120); }
    public void Activate() => Active = true;
    public void Deactivate() => Active = false;
    private static string Required(string value, int max) => !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= max ? value.Trim() : throw new ArgumentException("A required shipping value is invalid.");
    private static string? Normalize(string? value, int max) => string.IsNullOrWhiteSpace(value) ? null : value.Trim().Length <= max ? value.Trim() : throw new ArgumentException("A shipping location is too long.");
}

public sealed class DeliverySlot
{
    private DeliverySlot() { Name = string.Empty; }
    private DeliverySlot(Guid id, string name, int? dayOfWeek, TimeSpan startTime, TimeSpan endTime, int capacity) { Id = id; Update(name, dayOfWeek, startTime, endTime, capacity); Active = true; }
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public int? DayOfWeek { get; private set; }
    public TimeSpan StartTime { get; private set; }
    public TimeSpan EndTime { get; private set; }
    public int Capacity { get; private set; }
    public bool Active { get; private set; }
    public static DeliverySlot Create(string name, int? dayOfWeek, TimeSpan startTime, TimeSpan endTime, int capacity) => new(Guid.NewGuid(), name, dayOfWeek, startTime, endTime, capacity);
    public void Update(string name, int? dayOfWeek, TimeSpan startTime, TimeSpan endTime, int capacity) { Name = !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= 120 ? name.Trim() : throw new ArgumentException("Slot name is invalid."); if (dayOfWeek is < 0 or > 6) throw new ArgumentOutOfRangeException(nameof(dayOfWeek)); if (endTime <= startTime) throw new ArgumentException("Slot end must be after start."); if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity)); DayOfWeek = dayOfWeek; StartTime = startTime; EndTime = endTime; Capacity = capacity; }
    public void Activate() => Active = true;
    public void Deactivate() => Active = false;
}
