using OnlineShop.Storefront.Application.State;
using OnlineShop.Storefront.Infrastructure.Api;
using OnlineShop.Storefront.Application.Interfaces;
using OnlineShop.Storefront.Application.Localization;
using OnlineShop.Storefront.Models;
using Xunit;
using WebApp.Infrastructure.Demo;

namespace Storefront.Tests;

public sealed class StateTests
{
    [Theory]
    [InlineData(999, "999 گرم")]
    [InlineData(1000, "1 کیلوگرم")]
    [InlineData(1500, "1.5 کیلوگرم")]
    public void Weight_formatter_uses_gram_threshold(int grams, string expected)
    {
        Assert.Equal(expected, WeightFormatter.FormatGrams(grams, value => value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void Theme_changes_are_validated_and_do_not_change_the_language()
    {
        var preferences = new UserPreferencesService();
        preferences.SetCulture("fa-IR");
        var notifications = 0;
        preferences.Changed += () => notifications++;
        preferences.SetTheme("dark");
        preferences.SetTheme("dark");
        Assert.Equal("dark", preferences.Theme);
        Assert.Equal("fa-IR", preferences.Culture.Name);
        Assert.Equal(1, notifications);
        Assert.Throws<ArgumentException>(() => preferences.SetTheme("unknown"));
        Assert.Equal("dark", preferences.Theme);
    }

    [Fact]
    public async Task Cart_reconciles_server_totals_and_removes_zero_quantity()
    {
        var state = new CartStateService(new DemoStoreApiClient());
        Assert.True(await state.AddAsync("avocado"));
        Assert.True(await state.SetQuantityAsync("avocado", 3));
        Assert.Equal(10.83m, state.Cart.Total);
        Assert.Equal(3, state.Cart.ItemCount);
        Assert.True(await state.SetQuantityAsync("avocado", 0));
        Assert.Empty(state.Cart.Items);
        Assert.Equal(0, state.Cart.Total);
    }

    [Fact]
    public async Task Failed_mutation_keeps_previous_cart_and_reports_error()
    {
        var state = new CartStateService(new DemoStoreApiClient());
        await state.AddAsync("avocado");
        var before = state.Cart;
        Assert.False(await state.SetQuantityAsync("avocado", 100));
        Assert.Same(before, state.Cart);
        Assert.NotNull(state.Error);
        Assert.False(state.Busy);
        Assert.True(await state.SetQuantityAsync("avocado", 2));
        Assert.Null(state.Error);
    }

    [Fact]
    public async Task Concurrent_initialization_is_deduplicated_and_mutations_are_serialized()
    {
        var api = new DelayedCart();
        var state = new CartStateService(api);
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => state.EnsureLoadedAsync()));
        Assert.Equal(1, api.Reads);
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => state.AddAsync("avocado")));
        Assert.Equal(1, api.MaxConcurrent);
        Assert.Equal(5, state.Cart.ItemCount);
    }

    [Fact]
    public async Task Checkout_locks_cart_mutations_until_server_confirmation()
    {
        var state = new CartStateService(new DemoStoreApiClient());
        await state.AddAsync("avocado");
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var confirmation = new TaskCompletionSource<OrderReceipt>(TaskCreationOptions.RunContinuationsAsynchronously);
        var orders = new StubOrders(() => { started.SetResult(); return confirmation.Task; });
        var checkout = state.PlaceOrderAsync(orders, new("home", "morning"));
        await started.Task;
        Assert.True(state.Busy);
        var change = state.AddAsync("milk");
        Assert.False(change.IsCompleted);
        confirmation.SetResult(new("server-order", "Confirmed", 3.80m, "TOM"));
        Assert.Equal("server-order", (await checkout).Id);
        Assert.True(await change);
        Assert.False(state.Busy);
    }

    [Fact]
    public async Task Checkout_does_not_submit_an_empty_cart()
    {
        var state = new CartStateService(new DemoStoreApiClient());
        var called = false;
        var orders = new StubOrders(() => { called = true; return Task.FromResult(new OrderReceipt("unexpected", "Confirmed", 0, "TOM")); });
        await Assert.ThrowsAsync<ApiException>(() => state.PlaceOrderAsync(orders, new("home", "morning")));
        Assert.False(called);
        Assert.False(state.Busy);
    }

    [Fact]
    public async Task Post_confirmation_refresh_failure_preserves_the_order_receipt()
    {
        var api = new DelayedCart();
        var state = new CartStateService(api);
        await state.AddAsync("avocado");
        var orders = new StubOrders(() => { api.FailReads = true; return Task.FromResult(new OrderReceipt("confirmed", "Confirmed", 3.80m, "TOM")); });
        Assert.Equal("confirmed", (await state.PlaceOrderAsync(orders, new("home", "morning"))).Id);
        Assert.NotNull(state.Error);
    }

    [Fact]
    public async Task Wishlist_toggles_shared_state_and_unknown_item_does_not_erase_saved_items()
    {
        var state = new WishlistStateService(new DemoStoreApiClient());
        await state.ToggleAsync("milk");
        Assert.True(state.Contains("milk"));
        await state.ToggleAsync("unknown");
        Assert.True(state.Contains("milk"));
        Assert.NotNull(state.Error);
        await state.ToggleAsync("milk");
        Assert.Empty(state.Items);
    }

    [Fact]
    public void Compare_state_keeps_at_most_two_products_and_toggles_items()
    {
        var state = new CompareStateService();
        var first = new Product("one", "One", "cat", "each", 1, "TOM", "one.jpg", "First");
        var second = first with { Id = "two", Name = "Two" };
        var third = first with { Id = "three", Name = "Three" };

        Assert.True(state.Toggle(first));
        Assert.True(state.Toggle(second));
        Assert.False(state.Toggle(third));
        Assert.Equal(2, state.Items.Count);
        Assert.True(state.Contains("one"));
        Assert.True(state.Toggle(first));
        Assert.Single(state.Items);
        Assert.DoesNotContain(state.Items, product => product.Id == "one");
    }

    [Fact]
    public async Task Demo_filters_and_paginates_without_claiming_real_orders()
    {
        var api = new DemoStoreApiClient();
        var result = await api.GetProductsAsync(new(CategoryId: "produce", Sort: "price-asc", PageSize: 2));
        Assert.Equal(3, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.True(result.Items[0].Price <= result.Items[1].Price);
        Assert.All((await api.GetProductsAsync(new(Collection: "offers"))).Items, p => Assert.True(p.OriginalPrice > p.Price));
        await Assert.ThrowsAsync<ApiException>(() => api.PlaceOrderAsync(new("demo-home", "demo-morning")));
        Assert.Empty(await api.GetOrdersAsync());
    }

    [Fact]
    public void Culture_changes_direction_and_translates_primary_navigation()
    {
        var preferences = new UserPreferencesService();
        var text = new StorefrontText(preferences);
        preferences.SetCulture("fa-IR");
        Assert.True(preferences.IsRtl);
        Assert.Equal("خانه", text["Home"]);
        preferences.SetCulture("en-US");
        Assert.False(preferences.IsRtl);
        Assert.Equal("My basket", text["My basket"]);
    }

    private sealed class DelayedCart : ICartApiClient
    {
        private readonly DemoStoreApiClient inner = new();
        private int concurrent;
        public int Reads;
        public int MaxConcurrent;
        public bool FailReads;
        public async Task<CartSnapshot> GetCartAsync(CancellationToken cancellationToken = default)
        { Interlocked.Increment(ref Reads); if (FailReads) throw new ApiException("Refresh failed"); await Task.Delay(15, cancellationToken); return await inner.GetCartAsync(cancellationToken); }
        public async Task<CartSnapshot> AddItemAsync(CartItemRequest request, CancellationToken cancellationToken = default)
        {
            MaxConcurrent = Math.Max(MaxConcurrent, Interlocked.Increment(ref concurrent));
            try { await Task.Delay(15, cancellationToken); return await inner.AddItemAsync(request, cancellationToken); }
            finally { Interlocked.Decrement(ref concurrent); }
        }
        public Task<CartSnapshot> SetQuantityAsync(string lineId, int quantity, CancellationToken cancellationToken = default) => inner.SetQuantityAsync(lineId, quantity, cancellationToken);
        public Task<CartSnapshot> RemoveItemAsync(string lineId, CancellationToken cancellationToken = default) => inner.RemoveItemAsync(lineId, cancellationToken);
    }
    private sealed class StubOrders(Func<Task<OrderReceipt>> place) : IOrderApiClient
    {
        public Task<IReadOnlyList<OrderReceipt>> GetOrdersAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<OrderReceipt>>([]);
        public Task<OrderReceipt> PlaceOrderAsync(OrderRequest request, CancellationToken cancellationToken = default) => place();
    }
}
