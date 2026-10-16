using OnlineShop.Storefront.Models;
namespace OnlineShop.Storefront.Application.State;

public sealed class DeliveryAddressStateService
{
    public Address? Selected { get; private set; }
    public event Action? Changed;
    public void Select(Address? address) { Selected = address; Changed?.Invoke(); }
}
