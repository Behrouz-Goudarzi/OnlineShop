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
        var normalizedName = Guard.Required(name, 120, "نام منطقه");
        var normalizedCode = Guard.Required(code, 50, "کد منطقه");
        var normalizedProvince = Guard.Optional(province, 120, "استان");
        var normalizedCity = Guard.Optional(city, 120, "شهر");

        Name = normalizedName;
        Code = normalizedCode;
        Province = normalizedProvince;
        City = normalizedCity;
    }
}
