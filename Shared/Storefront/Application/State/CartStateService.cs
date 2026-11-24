using OnlineShop.Storefront.Application.Interfaces;
using OnlineShop.Storefront.Infrastructure.Api;
using OnlineShop.Storefront.Models;

namespace OnlineShop.Storefront.Application.State;

public sealed class CartStateService(ICartApiClient api)
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private bool loaded;
    public CartSnapshot Cart { get; private set; } = CartSnapshot.Empty;
    public bool Busy { get; private set; }
    public string? Error { get; private set; }
    public event Action? Changed;
    public Task<bool> EnsureLoadedAsync(CancellationToken ct = default) => ExecuteAsync(() => api.GetCartAsync(ct), true, ct);
    public Task<bool> RefreshAsync(CancellationToken ct = default) => ExecuteAsync(() => api.GetCartAsync(ct), false, ct);
    public Task<bool> AddAsync(string productId, CancellationToken ct = default) => ExecuteAsync(() => api.AddItemAsync(new(productId, 1), ct), false, ct);
    public async Task<bool> AddAsync(Product product, CancellationToken ct = default)
    {
        if (!await EnsureLoadedAsync(ct)) return false;
        var line = Cart.Items.FirstOrDefault(item => item.Product.Id == product.Id);
        var amount = product.Purchase.ByWeight
            ? line is null ? product.Purchase.MinimumQuantity : product.Purchase.Step
            : 1;
        return await ExecuteAsync(() => api.AddItemAsync(new(product.Id, amount), ct), false, ct);
    }
    public Task<bool> SetQuantityAsync(string lineId, int quantity, CancellationToken ct = default) => quantity < 1
        ? RemoveAsync(lineId, ct) : ExecuteAsync(() => api.SetQuantityAsync(lineId, quantity, ct), false, ct);
    public Task<bool> RemoveAsync(string lineId, CancellationToken ct = default) => ExecuteAsync(() => api.RemoveItemAsync(lineId, ct), false, ct);

    public async Task<OrderReceipt> PlaceOrderAsync(IOrderApiClient orders, OrderRequest request, CancellationToken ct = default)
    {
        await gate.WaitAsync(ct);
        try
        {
            Busy = true; Error = null; Changed?.Invoke();
            Cart = await api.GetCartAsync(ct);
            loaded = true;
            if (Cart.Items.Count == 0) throw new ApiException("سبد خرید شما خالی است.");
            var orderRequest = request with
            {
                Lines = Cart.Items.Select(line => new OrderLineRequest(line.Product.Id, line.Quantity)).ToArray()
            };
            var receipt = await orders.PlaceOrderAsync(orderRequest, ct);
            // A refresh failure must not hide a successfully received order confirmation.
            try { Cart = await api.GetCartAsync(ct); }
            catch (ApiException ex) { Error = ex.Message; }
            return receipt;
        }
        finally { Busy = false; gate.Release(); Changed?.Invoke(); }
    }

    private async Task<bool> ExecuteAsync(Func<Task<CartSnapshot>> operation, bool onlyIfNeeded, CancellationToken ct)
    {
        await gate.WaitAsync(ct);
        try
        {
            if (onlyIfNeeded && loaded) return true;
            Busy = true; Error = null; Changed?.Invoke();
            // Commit only a successful server response. On failure the previous cart is retained.
            try
            {
                Cart = await operation();
            }
            catch (ApiException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Conflict)
            {
                // Re-read the server version once before retrying a stale cart mutation.
                Cart = await api.GetCartAsync(ct);
                Cart = await operation();
            }
            loaded = true;
            return true;
        }
        catch (ApiException ex) { Error = ex.Message; return false; }
        finally { Busy = false; gate.Release(); Changed?.Invoke(); }
    }
}

