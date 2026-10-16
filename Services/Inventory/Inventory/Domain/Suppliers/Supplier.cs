using OnlineShop.Shared.Kernel;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Inventory.Domain.Suppliers.Enumerations;

namespace OnlineShop.Services.Inventory.Domain.Suppliers;

internal sealed class Supplier : AggregateRoot<SupplierId>
{
    private Supplier(SupplierId id, string name, SupplierKind kind, string? phone, string? notes) : base(id)
    { Name = Guard.NotEmpty(name, nameof(name)); Kind = kind; Phone = Normalize(phone); Notes = Normalize(notes); IsActive = true; }
    private Supplier() : base(default) { Name = string.Empty; Kind = null!; }
    public string Name { get; private set; }
    public SupplierKind Kind { get; private set; }
    public string? Phone { get; private set; }
    public string? Notes { get; private set; }
    public bool IsActive { get; private set; }
    public static Supplier Create(string name, SupplierKind kind, string? phone = null, string? notes = null) => new(SupplierId.New(), name, kind ?? throw new ArgumentNullException(nameof(kind)), phone, notes);
    public void UpdateContact(string? phone, string? notes) { Phone = Normalize(phone); Notes = Normalize(notes); }
    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
