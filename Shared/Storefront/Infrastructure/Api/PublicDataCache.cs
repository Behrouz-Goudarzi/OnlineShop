using System.Collections.Concurrent;

namespace OnlineShop.Storefront.Infrastructure.Api;

// Only public catalog data. A caller's cancellation never cancels a shared request.
public sealed class PublicDataCache
{
    private readonly ConcurrentDictionary<string, Entry> entries = new();
    private sealed record Entry(DateTimeOffset Expires, Lazy<Task<object>> Value);

    public async Task<T> GetAsync<T>(string key, Func<Task<T>> load, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var entry = entries.AddOrUpdate(key,
            _ => Create(), (_, old) => old.Expires > now ? old : Create());
        try { return (T)await entry.Value.Value.WaitAsync(ct); }
        catch
        {
            if (entry.Value.IsValueCreated && (entry.Value.Value.IsFaulted || entry.Value.Value.IsCanceled))
                ((ICollection<KeyValuePair<string, Entry>>)entries).Remove(new(key, entry));
            throw;
        }
        Entry Create() => new(now.AddSeconds(30), new(async () => (object)(await load())!, true));
    }
}
