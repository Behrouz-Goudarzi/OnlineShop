namespace OnlineShop.Shared.Contracts;

/// <summary>
/// Read side of Payments. Orders uses it to reject a payment channel that does not exist
/// or is switched off before the order is written.
/// </summary>
public sealed record PaymentChannelSnapshot(Guid ChannelId, string Title, bool IsActive);

/// <summary>A null result means the channel does not exist in Payments.</summary>
public interface IPaymentChannelSnapshotReader
{
    Task<PaymentChannelSnapshot?> GetAsync(Guid channelId, CancellationToken cancellationToken = default);
}
