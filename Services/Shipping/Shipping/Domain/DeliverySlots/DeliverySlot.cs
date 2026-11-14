using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Shipping.Domain.DeliverySlots;

internal sealed class DeliverySlot : AggregateRoot<Guid>
{
    private DeliverySlot() : base(default) { }

    private DeliverySlot(string name, int? dayOfWeek, TimeSpan startTime, TimeSpan endTime, int capacity)
        : base(Guid.NewGuid())
    {
        Apply(name, dayOfWeek, startTime, endTime, capacity);
        Active = true;
    }

    public string Name { get; private set; } = string.Empty;
    public int? DayOfWeek { get; private set; }
    public TimeSpan StartTime { get; private set; }
    public TimeSpan EndTime { get; private set; }
    public int Capacity { get; private set; }
    public bool Active { get; private set; }

    public static DeliverySlot Create(string name, int? dayOfWeek, TimeSpan startTime, TimeSpan endTime, int capacity) =>
        new(name, dayOfWeek, startTime, endTime, capacity);

    public void Update(string name, int? dayOfWeek, TimeSpan startTime, TimeSpan endTime, int capacity) =>
        Apply(name, dayOfWeek, startTime, endTime, capacity);

    public void Activate() => Active = true;
    public void Deactivate() => Active = false;

    private void Apply(string name, int? dayOfWeek, TimeSpan startTime, TimeSpan endTime, int capacity)
    {
        var normalizedName = name?.Trim();
        if (string.IsNullOrEmpty(normalizedName) || normalizedName.Length > 120)
            throw new ArgumentException("The delivery slot name is invalid.", nameof(name));
        if (dayOfWeek is < 0 or > 6) throw new ArgumentOutOfRangeException(nameof(dayOfWeek));
        if (endTime <= startTime) throw new ArgumentException("The delivery slot end must be after its start.", nameof(endTime));
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));

        Name = normalizedName;
        DayOfWeek = dayOfWeek;
        StartTime = startTime;
        EndTime = endTime;
        Capacity = capacity;
    }
}
