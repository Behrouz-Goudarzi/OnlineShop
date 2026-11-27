using System.Text.Json;
using Microsoft.JSInterop;
using OnlineShop.Storefront.Application.State;

namespace OnlineShop.Storefront.Infrastructure.Api;

/// <summary>
/// Stores the refresh token in the browser's local storage for the current origin.
/// Storage failures are swallowed: the in-memory session stays authoritative and the user is
/// simply asked to sign in again after a reload.
/// </summary>
public sealed class LocalStorageTokenStorage(IJSRuntime js) : ITokenStorage
{
    public const string StorageKey = "onlineshop.auth.refresh.v1";

    public async ValueTask<PersistedSession?> ReadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var raw = await js.InvokeAsync<string?>("localStorage.getItem", cancellationToken, StorageKey);
            if (string.IsNullOrWhiteSpace(raw)) return null;
            var stored = JsonSerializer.Deserialize<PersistedSession>(raw);
            return stored is null || string.IsNullOrWhiteSpace(stored.RefreshToken) || stored.RefreshToken.Length < 40
                ? null
                : stored;
        }
        catch (Exception ex) when (ex is JSException or JsonException or InvalidOperationException or TaskCanceledException)
        {
            return null;
        }
    }

    public async ValueTask WriteAsync(PersistedSession session, CancellationToken cancellationToken = default)
    {
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", cancellationToken, StorageKey, JsonSerializer.Serialize(session));
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException or TaskCanceledException)
        {
            // A full or blocked storage keeps the user signed in for this tab only.
        }
    }

    public async ValueTask ClearAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await js.InvokeVoidAsync("localStorage.removeItem", cancellationToken, StorageKey);
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException or TaskCanceledException)
        {
            // Nothing to do: the value expires on its own and the server revokes it on sign out.
        }
    }
}
