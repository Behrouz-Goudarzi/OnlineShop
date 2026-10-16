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
    public Task ToggleAsync(string id, CancellationToken ct = default) => RunAsync(id, ct);
    private async Task RunAsync(string? id, CancellationToken ct)
    {
        await gate.WaitAsync(ct);
        try
        {
            if (id is null && loaded) return;
            Busy = true; Error = null; Changed?.Invoke();
            if (!loaded) { Items = await api.GetWishlistAsync(ct); loaded = true; }
            if (id is not null) Items = await api.SetSavedAsync(id, !Contains(id), ct);
        }
        catch (ApiException ex) { Error = ex.Message; }
        finally { Busy = false; gate.Release(); Changed?.Invoke(); }
    }
}
