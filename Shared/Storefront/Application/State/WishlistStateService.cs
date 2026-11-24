using OnlineShop.Storefront.Application.Interfaces;
using OnlineShop.Storefront.Infrastructure.Api;
using OnlineShop.Storefront.Models;

namespace OnlineShop.Storefront.Application.State;

public sealed class WishlistStateService(IWishlistApiClient api)
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private bool loaded;
    public IReadOnlyList<Product> Items { get; private set; } = [];
    public bool Busy { get; private set; }
    public string? Error { get; private set; }
    public event Action? Changed;
    public bool Contains(string id) => Items.Any(p => p.Id == id);
    public Task LoadAsync(CancellationToken ct = default) => RunAsync(null, ct);
    public Task ToggleAsync(string id, CancellationToken ct = default) => RunAsync(id, null, ct);

    /// <summary>
    /// Flips the heart immediately for a product already in hand, then reconciles with the server
    /// and rolls back if the call fails.
    /// </summary>
    public Task ToggleAsync(Product product, CancellationToken ct = default) => RunAsync(product.Id, product, ct);

    private Task RunAsync(string? id, CancellationToken ct) => RunAsync(id, null, ct);

    private async Task RunAsync(string? id, Product? optimistic, CancellationToken ct)
    {
        await gate.WaitAsync(ct);
        try
        {
            if (id is null && loaded) return;
            Busy = true; Error = null; Changed?.Invoke();
            if (!loaded) { Items = await api.GetWishlistAsync(ct); loaded = true; }
            if (id is null) return;

            var removing = Contains(id);
            if (optimistic is not null)
            {
                Items = removing ? Items.Where(item => item.Id != id).ToArray() : [.. Items, optimistic];
                Changed?.Invoke();
            }

            try
            {
                Items = await api.SetSavedAsync(id, !removing, ct);
            }
            catch (ApiException ex)
            {
                Error = ex.Message;
                try { Items = await api.GetWishlistAsync(ct); }
                catch (ApiException)
                {
                    if (optimistic is not null)
                        Items = removing ? [.. Items, optimistic] : Items.Where(item => item.Id != id).ToArray();
                }
            }
        }
        catch (ApiException ex) { Error = ex.Message; }
        finally { Busy = false; gate.Release(); Changed?.Invoke(); }
    }
}
