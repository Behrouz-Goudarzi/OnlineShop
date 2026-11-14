using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Shipping.Domain.Zones;

internal sealed class ShippingZone : AggregateRoot<Guid>
{
    private ShippingZone() : base(default) { }

    private ShippingZone(string name, string code, string? province, string? city) : base(Guid.NewGuid())
    {
        Apply(name, code, province, city);
        Active = true;
    }

    public string Name { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;
    public string? Province { get; private set; }
    public string? City { get; private set; }
    public bool Active { get; private set; }

    public static ShippingZone Create(string name, string code, string? province, string? city) =>
        new(name, code, province, city);

    public void Update(string name, string code, string? province, string? city) =>
        Apply(name, code, province, city);

    public void Activate() => Active = true;
    public void Deactivate() => Active = false;

    private void Apply(string name, string code, string? province, string? city)
    {
        var normalizedName = Required(name, 120, "shipping zone name");
        var normalizedCode = Required(code, 50, "shipping zone code");
        var normalizedProvince = Normalize(province, 120, "shipping province");
        var normalizedCity = Normalize(city, 120, "shipping city");

        Name = normalizedName;
        Code = normalizedCode;
        Province = normalizedProvince;
        City = normalizedCity;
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
