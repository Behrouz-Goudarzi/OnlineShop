using Microsoft.Extensions.Logging;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Api.Infrastructure.Notifications;

/// <summary>
/// Default notification seam. No SMS or mail provider is configured in this deployment, so messages
/// are logged and reported as delivered. Swapping in a real provider is a single registration change;
/// callers already treat delivery as fire-and-forget, so a provider failure never blocks a business action.
/// </summary>
internal sealed class LoggingNotificationSink(ILogger<LoggingNotificationSink> logger) : INotificationSink
{
    public Task SendAsync(NotificationMessage message, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Notification queued. Channel={Channel} Recipient={Recipient} Subject={Subject}",
            message.Channel, Mask(message.Recipient), message.Subject);
        return Task.CompletedTask;
    }

    private static string Mask(string recipient)
    {
        if (string.IsNullOrEmpty(recipient)) return "(empty)";
        var at = recipient.IndexOf('@');
        if (at > 1) return $"{recipient[0]}***{recipient[at..]}";
        return recipient.Length <= 4 ? "***" : $"***{recipient[^4..]}";
    }
}
