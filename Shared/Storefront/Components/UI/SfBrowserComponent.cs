using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace OnlineShop.Storefront.Components.UI;

public abstract class SfBrowserComponent : ComponentBase, IAsyncDisposable
{
    [Inject] public IJSRuntime JS { get; set; } = default!;
    protected ElementReference Root;
    protected abstract string Behavior { get; }
    protected virtual object Settings => new { };
    private IJSObjectReference? module;
    private DotNetObjectReference<SfBrowserComponent>? reference;
    private int? handle;
    private bool disposed;
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (disposed) return;
        try {
            if (firstRender) {
                module = await JS.InvokeAsync<IJSObjectReference>("import", "./_content/OnlineShop.Storefront/js/ui.js");
                if (disposed) { await module.DisposeAsync(); return; }
                reference = DotNetObjectReference.Create<SfBrowserComponent>(this);
                handle = await module.InvokeAsync<int>("attach", Root, Behavior, Settings, reference);
            } else if (module is not null && handle is not null) {
                await module.InvokeVoidAsync("update", handle, Settings);
            }
        } catch (JSDisconnectedException) { }
    }
    [JSInvokable] public Task HandleBrowserEvent(string value) => disposed ? Task.CompletedTask : InvokeAsync(async () => { await OnBrowserEvent(value); StateHasChanged(); });
    protected virtual Task OnBrowserEvent(string value) => Task.CompletedTask;
    public async ValueTask DisposeAsync()
    {
        disposed = true;
        try {
            if (module is not null) {
                if (handle is not null) await module.InvokeVoidAsync("detach", handle);
                await module.DisposeAsync();
            }
        } catch (JSDisconnectedException) { }
        reference?.Dispose();
        GC.SuppressFinalize(this);
    }
}
