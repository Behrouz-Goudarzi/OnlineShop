namespace OnlineShop.Shared.Contracts;

public enum NotificationChannel
{
    Email = 1,
    Sms = 2,
    InApp = 3
}

public sealed record NotificationMessage(NotificationChannel Channel, string Recipient, string Subject, string Body);

/// <summary>
/// The outbound notification seam. Callers hand a message to a queue-backed sink and never wait on a
/// provider, so a failed SMS or email can never roll back the business action that triggered it.
/// </summary>
public interface INotificationSink
{
    Task SendAsync(NotificationMessage message, CancellationToken cancellationToken = default);
}
