using System.Collections.Concurrent;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Integration.Tests.Infrastructure;

public sealed class RecordingNotificationSink : INotificationSink
{
    private readonly ConcurrentQueue<NotificationMessage> _messages = new();

    public IReadOnlyList<NotificationMessage> Messages => _messages.ToArray();

    public Task SendAsync(NotificationMessage message, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _messages.Enqueue(message);
        return Task.CompletedTask;
    }

    public void Clear()
    {
        while (_messages.TryDequeue(out _)) { }
    }
}
