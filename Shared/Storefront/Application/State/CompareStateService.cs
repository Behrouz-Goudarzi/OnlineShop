using OnlineShop.Storefront.Models;

namespace OnlineShop.Storefront.Application.State;

public sealed class CompareStateService
{
    public const int MaximumItems = 2;
    private readonly List<Product> items = [];

    public IReadOnlyList<Product> Items => items;
    public event Action? Changed;

    public bool Contains(string productId) => items.Any(product => product.Id == productId);

    public bool Toggle(Product product)
    {
        if (Contains(product.Id))
        {
            items.RemoveAll(item => item.Id == product.Id);
            Changed?.Invoke();
            return true;
        }

        if (items.Count >= MaximumItems)
        {
            return false;
        }

        items.Add(product);
        Changed?.Invoke();
        return true;
    }

    public void Remove(string productId)
    {
        if (items.RemoveAll(item => item.Id == productId) > 0)
        {
            Changed?.Invoke();
        }
    }
}
