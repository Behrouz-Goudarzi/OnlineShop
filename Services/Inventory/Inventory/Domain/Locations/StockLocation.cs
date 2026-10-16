using OnlineShop.Shared.Kernel;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Inventory.Domain.Locations.Enumerations;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;

namespace OnlineShop.Services.Inventory.Domain.Locations;

internal sealed class StockLocation : AggregateRoot<StockLocationId>
{
    private StockLocation(StockLocationId id, string name, StockLocationKind kind, string? address) : base(id)
    { Name = Guard.NotEmpty(name, nameof(name)); Kind = kind; Address = NormalizeAddress(address); IsActive = true; }
    private StockLocation() : base(default) { Name = string.Empty; Kind = null!; }
    public string Name { get; private set; }
    public StockLocationKind Kind { get; private set; }
    public string? Address { get; private set; }
    public bool IsActive { get; private set; }
    public static StockLocation Create(string name, StockLocationKind kind, string? address = null) => new(StockLocationId.New(), name, kind ?? throw new ArgumentNullException(nameof(kind)), address);
    public void Rename(string name) => Name = Guard.NotEmpty(name, nameof(name));
    public void ChangeAddress(string? address) => Address = NormalizeAddress(address);
    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
    private static string? NormalizeAddress(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
