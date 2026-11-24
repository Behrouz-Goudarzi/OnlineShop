using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Shipping.Domain.DeliverySlots;

internal sealed class DeliverySlot : AggregateRoot<Guid>
{
    private DeliverySlot() : base(default) { }

    private DeliverySlot(string name, int? dayOfWeek, TimeSpan startTime, TimeSpan endTime, int capacity,
        Guid? zoneId, Guid? methodId)
        : base(Guid.NewGuid())
    {
        Apply(name, dayOfWeek, startTime, endTime, capacity, zoneId, methodId);
        Active = true;
    }

    public string Name { get; private set; } = string.Empty;
    public int? DayOfWeek { get; private set; }
    public TimeSpan StartTime { get; private set; }
    public TimeSpan EndTime { get; private set; }
    public int Capacity { get; private set; }

    /// <summary>Null means the slot is offered in every zone.</summary>
    public Guid? ZoneId { get; private set; }

    /// <summary>Null means the slot is offered for every shipping method.</summary>
    public Guid? MethodId { get; private set; }

    public bool Active { get; private set; }

    public static DeliverySlot Create(string name, int? dayOfWeek, TimeSpan startTime, TimeSpan endTime, int capacity,
        Guid? zoneId = null, Guid? methodId = null) =>
        new(name, dayOfWeek, startTime, endTime, capacity, zoneId, methodId);

    public void Update(string name, int? dayOfWeek, TimeSpan startTime, TimeSpan endTime, int capacity,
        Guid? zoneId = null, Guid? methodId = null) =>
        Apply(name, dayOfWeek, startTime, endTime, capacity, zoneId, methodId);

    /// <summary>True when this slot can be offered for the requested zone and method.</summary>
    public bool AppliesTo(Guid? zoneId, Guid? methodId) =>
        (ZoneId is null || zoneId is null || ZoneId == zoneId)
        && (MethodId is null || methodId is null || MethodId == methodId);

    public void Activate() => Active = true;
    public void Deactivate() => Active = false;

    private void Apply(string name, int? dayOfWeek, TimeSpan startTime, TimeSpan endTime, int capacity,
        Guid? zoneId, Guid? methodId)
    {
        var normalizedName = Guard.Required(name, 120, "عنوان بازهٔ تحویل");
        if (dayOfWeek is < 0 or > 6) throw new ArgumentOutOfRangeException(nameof(dayOfWeek));
        if (endTime <= startTime) throw new ArgumentException("پایان بازهٔ تحویل باید بعد از شروع آن باشد.", nameof(endTime));
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity), "ظرفیت بازه باید بیشتر از صفر باشد.");

        Name = normalizedName;
        DayOfWeek = dayOfWeek;
        StartTime = startTime;
        EndTime = endTime;
        Capacity = capacity;
        ZoneId = zoneId == Guid.Empty ? null : zoneId;
        MethodId = methodId == Guid.Empty ? null : methodId;
    }
}
