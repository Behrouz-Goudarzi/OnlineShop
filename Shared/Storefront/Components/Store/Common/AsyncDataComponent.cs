using Microsoft.AspNetCore.Components;
using OnlineShop.Storefront.Infrastructure.Api;

namespace OnlineShop.Storefront.Components.Store.Common;

public abstract class AsyncDataComponent<T> : ComponentBase, IDisposable
{
    private CancellationTokenSource? source;
    private string? previousKey;
    protected T? Data { get; private set; }
    protected bool Loading { get; private set; } = true;
    protected string? Error { get; private set; }
    protected virtual string LoadKey => GetType().FullName!;
    protected abstract Task<T> LoadAsync(CancellationToken ct);
    protected override Task OnParametersSetAsync()
    {
        if (previousKey == LoadKey) return Task.CompletedTask;
        previousKey = LoadKey;
        return ReloadAsync();
    }
    protected async Task ReloadAsync()
    {
        source?.Cancel(); source?.Dispose();
        var current = source = new();
        Loading = true; Error = null;
        try
        {
            var result = await LoadAsync(current.Token);
            if (!current.IsCancellationRequested) Data = result;
        }
        catch (OperationCanceledException) when (current.IsCancellationRequested) { }
        catch (ApiException ex) { if (!current.IsCancellationRequested) Error = ex.Message; }
        finally { if (ReferenceEquals(source, current)) Loading = false; }
    }
    public virtual void Dispose() { source?.Cancel(); source?.Dispose(); }
}
